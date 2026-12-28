"""Compara la fábrica entera, real frente a virtual, y dice qué cumple (D011).

Se le dan grabaciones de grabar_fabrica.py (o las de julio, Unity/Assets/DatosSimulacion/datosPieza*.json):

  py -3.12 virtual/validacion/comparar_fabrica.py --real "virtual/validacion/trazas/fabrica_pedidos_*.jsonl" --virtual "virtual/validacion/trazas/fabrica_virtual_*.jsonl"

El * vale por todas las grabaciones que empiecen igual. Con --salida guarda el informe y con --grafica, la gráfica.

También lee datos guardados por otros (el tipo se sabe por el final del nombre):
  .csv         exportación de InfluxDB, donde Influx_Collector.py guarda cada mensaje entero (campo `payload`)
  .txt o .log  lo que saca `mosquitto_sub -v -t "dt/#"`: en cada línea, el topic y el mensaje
El registro del propio broker (mosquitto.log) NO sirve: apunta que pasó un mensaje, pero no lo que decía.

Cómo funciona:
1. Separa la grabación en ciclos: «guardar» (la pieza entra y acaba en el almacén) y «pedir» (sale del
   almacén y acaba en la salida). Un ciclo empieza cuando otra pieza entra o cuando el almacén saca otra
   caja, así que hay que ESPERAR al semáforo en verde antes de meter o pedir la siguiente.
2. En cada ciclo busca los momentos clave (HITOS) y mide lo que se tarda de uno a otro (TRAMOS).
3. Compara la media de cada tramo, color por color. Cumple si todos los colores se desvían un 10 % o menos, o 0,4 s o menos (D011: el
   programa publica cada 0,2 s, así que cada momento puede llegar 0,2 s tarde).

Sale con código 0 si todo lo comparado cumple y 1 si no.
"""

import argparse
import csv
import glob
import json
import statistics
import sys
from pathlib import Path

AQUI = Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI))

from a_eventos import leer_traza, ts_a_segundos   # noqa: E402

TOLERANCIA, MARGEN_S = 0.10, 0.4
COLORES = {"WHITE": "blanca", "RED": "roja", "BLUE": "azul"}

# --- Hitos --------------------------------------------------------------------
# hito: (topic, condición, qué vez dentro del ciclo). Cuenta cada vez que la condición pasa a cumplirse.

def _al_dejar(clave):
  """«Deja de» hacer algo: solo vale si antes se ha visto haciéndolo, no con el primer mensaje."""
  def condicion(p):
    return not p[clave]
  condicion.necesita_antes = True
  return condicion


_caja_fuera = ("dt/hbw/belt", lambda p: p["belt_speed"] and p["rot_direction"] == "CW", 1)
_caja_en_espera = ("dt/hbw/belt", lambda p: p["isTriggeredOut"], 1)
_caja_vuelve = ("dt/hbw/belt", lambda p: p["belt_speed"] and p["rot_direction"] == "CCW", 1)
_caja_recogida = ("dt/hbw/belt", lambda p: p["isTriggeredIn"], 2)
def _aviso(condicion):
  """Cada mensaje es una lectura nueva, aunque traiga lo mismo que la anterior (color y chip)."""
  condicion.cada_mensaje = True
  return condicion


_coge = lambda n: ("dt/vgr/grip", lambda p: p["active"], n)          # noqa: E731
_suelta = lambda n: ("dt/vgr/grip", _al_dejar("active"), n)    # noqa: E731

HITOS = {
  "guardar": {
    "pieza en la entrada": ("dt/dps/dsi", lambda p: p["dsi_sensor"], 1),
    "la coge": _coge(1),
    "color leído": ("dt/dps/color", _aviso(lambda p: p["color"] in COLORES), 1),
    "caja en la cinta": _caja_fuera,
    "caja esperando": _caja_en_espera,
    "la deja en la caja": _suelta(1),
    "la caja vuelve": _caja_vuelve,
    "caja en la horquilla": _caja_recogida,
  },
  "pedir": {
    "caja en la cinta": _caja_fuera,
    "caja esperando": _caja_en_espera,
    "la coge del almacén": _coge(1),
    "la deja en el horno": _suelta(1),
    "la caja vuelve": _caja_vuelve,
    "caja en la horquilla": _caja_recogida,
    "entra al horno": ("dt/mpo/oven", lambda p: p["move2Ref5"], 1),
    "horneando": ("dt/mpo/oven", lambda p: p["lights"], 1),
    "sale del horno": ("dt/mpo/oven", lambda p: p["move2Ref6"], 1),
    "brazo la coge": ("dt/mpo/arm", lambda p: p["vacuum"], 1),
    "brazo la deja": ("dt/mpo/arm", _al_dejar("vacuum"), 1),
    "fresando": ("dt/mpo/turntable", lambda p: p["saw"], 1),
    "a la cinta": ("dt/mpo/belt", lambda p: p["active"], 1),   # el expulsor dura 0,1 s y a veces no se llega a publicar
    "entra a clasificar": ("dt/sld/belt", lambda p: p["entry_sensor"], 1),
    "llega a los cilindros": ("dt/sld/belt", lambda p: p["cylinder_sensor"], 1),
    "cilindro": ("dt/sld/cylinder", lambda p: p["active"], 1),
    "en su rampa": ("dt/sld/cylinder", lambda p: p["is_white"] or p["is_red"] or p["is_blue"], 1),
    "la coge de la rampa": _coge(2),
    "chip leído": ("dt/dps/nfc", _aviso(lambda p: p["id"]), 1),
    "en la salida": ("dt/dps/dso", lambda p: p["dso_sensor"], 1),
  },
}

# (estación, tramo, desde, hasta)
TRAMOS = {
  "guardar": [
    ("Robot", "de la entrada a cogerla", "pieza en la entrada", "la coge"),
    ("Robot", "cogerla → leer el color", "la coge", "color leído"),
    ("Almacén", "sacar la caja vacía por la cinta", "caja en la cinta", "caja esperando"),
    ("Robot", "leer el color → dejarla en la caja", "color leído", "la deja en la caja"),
    ("Almacén", "devolver la caja por la cinta", "la caja vuelve", "caja en la horquilla"),
    ("TOTAL", "de la entrada a la caja", "pieza en la entrada", "la deja en la caja"),
  ],
  "pedir": [
    ("Almacén", "sacar la caja por la cinta", "caja en la cinta", "caja esperando"),
    ("Robot", "del almacén al horno", "la coge del almacén", "la deja en el horno"),
    ("Almacén", "devolver la caja por la cinta", "la caja vuelve", "caja en la horquilla"),
    ("Horno", "dejarla → meter la bandeja", "la deja en el horno", "entra al horno"),
    ("Horno", "hornear", "horneando", "sale del horno"),
    ("Horno", "sacarla → cogerla con el brazo", "sale del horno", "brazo la coge"),
    ("Horno", "brazo del horno a la mesa", "brazo la coge", "brazo la deja"),
    ("Horno", "mesa: de dejarla a fresar", "brazo la deja", "fresando"),
    ("Horno", "mesa: de fresar a la cinta", "fresando", "a la cinta"),
    ("Clasificadora", "de la mesa a la entrada", "a la cinta", "entra a clasificar"),
    ("Clasificadora", "de la entrada a los cilindros", "entra a clasificar", "llega a los cilindros"),
    ("Clasificadora", "de los cilindros a la rampa", "llega a los cilindros", "en su rampa"),
    ("Robot", "ir a por ella a la rampa", "en su rampa", "la coge de la rampa"),
    ("Robot", "de la rampa al lector del chip", "la coge de la rampa", "chip leído"),
    ("Salida", "del chip a la salida", "chip leído", "en la salida"),
    ("TOTAL", "del almacén a la salida", "la coge del almacén", "en la salida"),
  ],
}


# --- Lectura --------------------------------------------------------------------

def _csv_influx(ruta):
  """Mensajes de un CSV de InfluxDB. Puede traer varias tablas seguidas, cada una con su cabecera."""
  csv.field_size_limit(10 ** 8)
  cabecera = None
  with open(ruta, encoding="utf-8-sig", newline="") as f:
    for fila in csv.reader(f):
      if not fila or fila[0].startswith("#"):
        continue
      if "topic" in fila:
        cabecera = fila
        continue
      if cabecera is None:
        continue
      d = dict(zip(cabecera, fila))
      texto = d.get("payload") or (d.get("_value") if d.get("_field") == "payload" else None)
      if texto:
        yield d["topic"], texto


def _mosquitto_sub(ruta):
  """Mensajes de `mosquitto_sub -v`: «topic mensaje». Si delante va la hora, no molesta."""
  for linea in Path(ruta).read_text(encoding="utf-8-sig", errors="replace").splitlines():
    antes, llave, resto = linea.partition("{")
    if llave and antes.split():
      yield antes.split()[-1], llave + resto


def _con_su_hora(pares):
  """Solo valen los mensajes que traen su hora (`ts`), que son todos los dt/*."""
  for topic, texto in pares:
    try:
      p = json.loads(texto)
    except ValueError:
      continue
    if isinstance(p, dict) and "ts" in p:
      yield 0, topic, p, False


def leer(ruta):
  """[(segundos, topic, datos, retenido)] de una grabación. Usa la hora que pone el programa, no la de llegada."""
  ruta = Path(ruta)
  if ruta.suffix == ".json":      # las de julio
    eventos = json.loads(ruta.read_text(encoding="utf-8-sig"))["eventos"]
    crudos = [(e["tiempoRelativoSegundos"], e["topic"], json.loads(e["payloadJson"]), False) for e in eventos]
  elif ruta.suffix == ".csv":
    crudos = _con_su_hora(_csv_influx(ruta))
  elif ruta.suffix in (".txt", ".log"):
    crudos = _con_su_hora(_mosquitto_sub(ruta))
  else:
    crudos = [(m["t_pc"], m["topic"], m["payload"], m["retain"]) for m in leer_traza(ruta)[1]]
  salida = []
  for t, topic, p, retenido in crudos:
    if topic.startswith("dt/") and isinstance(p, dict):
      salida.append((ts_a_segundos(p["ts"]) if "ts" in p else t, topic, p, retenido))
  return sorted(salida, key=lambda m: m[0])


class Flanco:
  """Avisa cuando una condición pasa a cumplirse. Lo retenido solo dice cómo estaba antes de grabar."""

  def __init__(self, topic, condicion):
    self.topic, self.condicion, self.antes = topic, condicion, None

  def mirar(self, topic, p, retenido):
    if topic != self.topic:
      return False
    ahora = bool(self.condicion(p)) if self._completo(p) else False
    antes, self.antes = self.antes, ahora
    if getattr(self.condicion, "cada_mensaje", False):
      return ahora and not retenido
    if antes is None and getattr(self.condicion, "necesita_antes", False):
      return False
    return ahora and not antes and not retenido

  def _completo(self, p):
    try:
      self.condicion(p)
      return True
    except KeyError:              # el primer mensaje del horno trae menos datos que los demás
      return False


def separar(mensajes):
  """Corta la grabación en ciclos: [{"tipo", "mensajes", "previos"}]."""
  entra, caja = Flanco(*HITOS["guardar"]["pieza en la entrada"][:2]), Flanco(*_caja_fuera[:2])
  ciclos, previo = [], {}
  ciclo = None
  for m in mensajes:
    _, topic, p, retenido = m
    nuevo = None
    if entra.mirar(topic, p, retenido):
      nuevo = "guardar"
    elif caja.mirar(topic, p, retenido):
      if ciclo and ciclo["tipo"] == "guardar" and not ciclo["caja"]:
        ciclo["caja"] = True      # la caja vacía para la pieza que acaba de entrar
      else:
        nuevo = "pedir"
    if nuevo:
      ciclo = {"tipo": nuevo, "caja": nuevo == "pedir", "mensajes": [], "previos": dict(previo)}
      ciclos.append(ciclo)
    if ciclo:
      ciclo["mensajes"].append(m)
    previo[topic] = p
  return ciclos


def hitos(ciclo):
  """{hito: segundos} de un ciclo y el color de la pieza."""
  t_de, color = {}, None
  vigilantes = {n: (Flanco(topic, cond), vez) for n, (topic, cond, vez) in HITOS[ciclo["tipo"]].items()}
  veces = dict.fromkeys(vigilantes, 0)
  corte = ciclo["mensajes"][0]
  for topic, p in ciclo["previos"].items():
    if topic != corte[1]:         # el mensaje que abre el ciclo sí tiene que contar como cambio
      for f, _ in vigilantes.values():
        f.mirar(topic, p, True)
  for t, topic, p, retenido in ciclo["mensajes"]:
    if topic == "dt/sld/cylinder" and p.get("cyl_color") in COLORES or topic == "dt/dps/color":
      color = color or COLORES.get(p.get("cyl_color") or p.get("color"))
    for n, (f, vez) in vigilantes.items():
      if f.mirar(topic, p, retenido):
        veces[n] += 1
        if veces[n] == vez:
          t_de[n] = t
  return t_de, color


def ciclos_de(rutas):
  salida = []
  for ruta in rutas:
    for c in separar(leer(ruta)):
      t, color = hitos(c)
      faltan = [n for n in HITOS[c["tipo"]] if n not in t]
      salida.append({"archivo": Path(ruta).name, "tipo": c["tipo"], "color": color or "?", "t": t, "faltan": faltan})
  return salida


# --- Comparación ------------------------------------------------------------------

def orden(ciclo):
  """Hitos por orden de llegada. Dos que llegan casi a la vez pueden salir cambiados: por eso no se exige."""
  return [n for n, _ in sorted(ciclo["t"].items(), key=lambda x: x[1])]


def tiempos(ciclos, desde, hasta):
  return [c["t"][hasta] - c["t"][desde] for c in ciclos if desde in c["t"] and hasta in c["t"]]


def desviacion(r, v):
  """(diferencia de las medias, si cumple)."""
  dif = statistics.mean(v) - statistics.mean(r)
  return dif, abs(dif) <= max(MARGEN_S, TOLERANCIA * abs(statistics.mean(r)))


def comparar(real, virtual):
  """Una fila por tramo: (tipo, estación, tramo, reales, virtuales, veredicto, colores que no cumplen).

  Solo entran los colores que están en las dos plantas: cada color va a una rampa, y la distancia cambia."""
  filas = []
  for tipo, tramos in TRAMOS.items():
    r_tipo, v_tipo = ([c for c in x if c["tipo"] == tipo] for x in (real, virtual))
    if not r_tipo and not v_tipo:
      continue
    for estacion, nombre, desde, hasta in tramos:
      por_color = {}
      for color in sorted({c["color"] for c in r_tipo + v_tipo}):
        x = [tiempos([c for c in lado if c["color"] == color], desde, hasta) for lado in (r_tipo, v_tipo)]
        if all(x):
          por_color[color] = x
      malos = []
      if por_color:
        r, v = (sum((x[i] for x in por_color.values()), []) for i in (0, 1))
        malos = [c for c, x in por_color.items() if not desviacion(*x)[1]]
        veredicto = "NO CUMPLE" if malos else "CUMPLE"
      else:
        r, v = tiempos(r_tipo, desde, hasta), tiempos(v_tipo, desde, hasta)
        veredicto = "sin datos " + " ni ".join(n for n, x in (("reales", r), ("virtuales", v)) if not x) if not (r and v) else "sin colores en común"
      filas.append((tipo, estacion, nombre, r, v, veredicto, malos))
  return filas


def _num(x):
  return "{:.1f}".format(x).replace(".", ",")


def informe(real, virtual, filas):
  L = ["# Comparación de la fábrica entera: real frente a virtual", "",
       "Hecho con `virtual/validacion/comparar_fabrica.py`. Cumple si la media se desvía un 10 % o menos, o 0,4 s o menos (D011).", ""]
  malos = [f for f in filas if f[5] == "NO CUMPLE"]
  comparados = [f for f in filas if "CUMPLE" in f[5]]
  L += ["**{} de {} tramos cumplen.**{}".format(len(comparados) - len(malos), len(comparados),
        " Por mirar: " + "; ".join("{} ({})".format(f[2], f[1].lower()) for f in malos) + "." if malos else ""), ""]
  for tipo in TRAMOS:
    suyas = [f for f in filas if f[0] == tipo]
    if not suyas:
      continue
    n = [sum(c["tipo"] == tipo for c in x) for x in (real, virtual)]
    L += ["## {} una pieza ({} ciclos reales, {} virtuales)".format(tipo.capitalize(), *n), "",
          "| Estación | Tramo | Real, s | Virtual, s | Diferencia | |", "|---|---|---|---|---|---|"]
    for _, estacion, nombre, r, v, veredicto, colores in suyas:
      def celda(x):
        if not x:
          return "–"
        return _num(statistics.mean(x)) + (" ({}–{})".format(_num(min(x)), _num(max(x))) if len(x) > 1 else "")
      dif = "–"
      if "CUMPLE" in veredicto:
        d = desviacion(r, v)[0]
        dif = "{}{} s ({:+.0f} %)".format("+" if d >= 0 else "−", _num(abs(d)), 100 * d / statistics.mean(r)).replace("(-", "(−")
      L.append("| {} | {} | {} | {} | {} | {} |".format(estacion, nombre, celda(r), celda(v), dif,
               {"CUMPLE": "✅", "NO CUMPLE": "❌ " + ", ".join(colores)}.get(veredicto, veredicto)))
    L.append("")
  L += ["Entre paréntesis, el tiempo más corto y el más largo.", "", "## Ciclos encontrados", "",
        "| Grabación | Ciclo | Color | Sin ver |", "|---|---|---|---|"]
  L += ["| {} | {} | {} | {} |".format(c["archivo"], c["tipo"], c["color"], ", ".join(c["faltan"]) or "–") for c in real + virtual]
  return "\n".join(L) + "\n"


def grafica(filas, ruta):
  """Dos barras por tramo, real y virtual. En rojo, el nombre de los tramos que no cumplen."""
  import matplotlib
  matplotlib.use("Agg")
  import matplotlib.pyplot as plt
  totales = ["{}: {} s en la real y {} s en la virtual".format(f[2], *(_num(statistics.mean(f[i])) for i in (3, 4)))
             for f in filas if f[1] == "TOTAL" and "CUMPLE" in f[5]]
  filas = [f for f in filas if "CUMPLE" in f[5] and f[1] != "TOTAL"][::-1]
  fig, ax = plt.subplots(figsize=(10, 1.5 + 0.45 * len(filas)))
  for desfase, i, color, nombre in ((0.2, 3, "#2a78d6", "Real"), (-0.2, 4, "#eb6834", "Virtual")):
    medias = [statistics.mean(f[i]) for f in filas]
    barras = ax.barh([y + desfase for y in range(len(filas))], medias, 0.36, color=color, label=nombre)
    ax.bar_label(barras, [_num(m) for m in medias], padding=3, fontsize=8, color="#444444")
  ax.set_yticks(range(len(filas)), ["{}: {}".format(f[1], f[2]) for f in filas])
  for texto, f in zip(ax.get_yticklabels(), filas):
    if f[5] == "NO CUMPLE":
      texto.set_color("#c0232b")
  ax.set_title(". ".join(t[0].upper() + t[1:] for t in totales), loc="left", fontsize=11, pad=24)
  ax.set_xlabel("Segundos. En rojo, los tramos que no cumplen")
  ax.spines[["top", "right"]].set_visible(False)
  ax.legend(frameon=False, loc="lower right", bbox_to_anchor=(1, 1), ncols=2)
  fig.tight_layout()
  fig.savefig(ruta, dpi=150)


def main(argv=None):
  p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
  p.add_argument("--real", nargs="+", required=True)
  p.add_argument("--virtual", nargs="+", required=True)
  p.add_argument("--salida", help="además de enseñarlo, lo guarda en este archivo .md")
  p.add_argument("--grafica", help="guarda también una gráfica .png (necesita matplotlib)")
  a = p.parse_args(argv)
  if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")
  archivos = {}
  for lado in ("real", "virtual"):
    archivos[lado] = sorted({r for patron in getattr(a, lado) for r in glob.glob(patron)})
    if not archivos[lado]:
      p.error("no encuentro ningún archivo de la {}: {}".format(lado, " ".join(getattr(a, lado))))
  real, virtual = ciclos_de(archivos["real"]), ciclos_de(archivos["virtual"])
  filas = comparar(real, virtual)
  texto = informe(real, virtual, filas)
  print(texto)
  if a.salida:
    Path(a.salida).write_text(texto, encoding="utf-8")
    print("Guardado en {}".format(a.salida))
  if not any("CUMPLE" in f[5] for f in filas):
    print("No hay nada que comparar: mira la tabla de ciclos encontrados.")
    return 1
  if a.grafica:
    grafica(filas, a.grafica)
  return 1 if any(f[5] == "NO CUMPLE" for f in filas) else 0


if __name__ == "__main__":
  sys.exit(main())
