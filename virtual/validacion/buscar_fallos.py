"""Avisa cuando una pieza no llega a tiempo al siguiente sensor, y junta las fotos de ese rato.

Lo usa grabar_fabrica.py en directo. También se puede pasar sobre una grabación ya hecha:

  py -3.12 virtual/validacion/buscar_fallos.py virtual/validacion/trazas/fabrica_ajustar_pedidos_….jsonl

Cómo funciona:
1. Sigue cada pieza por los momentos clave de comparar_fabrica.py (HITOS): la coge el robot, entra al horno…
2. Tras cada momento, espera el siguiente. Si tarda más de lo normal (HABITUAL) por FACTOR más MARGEN_S, avisa.
3. Dice cuál fue lo último que se vio, qué faltó y qué puede haber pasado. Eso último es una SUPOSICIÓN:
   los datos dicen dónde se perdió la pieza; el porqué se ve en las fotos.

Lo que NO ve: una pieza que se cae entre el lector del chip y la caja del almacén. Ahí no hay ningún sensor
y el programa sigue como si nada. Saldrá después, al pedirla: la caja estará vacía.
"""

import argparse
import sys
from datetime import datetime
from pathlib import Path

AQUI = Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI))

from a_eventos import leer_traza                     # noqa: E402
from comparar_fabrica import HITOS, Flanco           # noqa: E402

FACTOR, MARGEN_S = 1.5, 10      # provisionales: ajustar con las primeras grabaciones de la maqueta

# Segundo normal de cada momento desde que empieza el ciclo: mediana de los tres pedidos reales de julio y los
# ciclos de la virtual (guardar, solo de la virtual). La caja del almacén va aparte: se mueve a la vez que la pieza.
HABITUAL = {
  "guardar": [{"pieza en la entrada": 0, "la coge": 6.6, "color leído": 10.3, "caja en la cinta": 35.9, "caja esperando": 41.7,
               "la deja en la caja": 43.3, "la caja vuelve": 43.3, "caja en la horquilla": 45.2}],
  "pedir": [{"caja en la cinta": 0, "caja esperando": 6.0, "la coge del almacén": 9.2, "la deja en el horno": 21.0, "entra al horno": 24.0,
             "horneando": 27.7, "sale del horno": 35.0, "brazo la coge": 38.9, "brazo la deja": 49.9, "fresando": 53.2,
             "a la cinta": 60.6, "entra a clasificar": 62.6, "llega a los cilindros": 67.4, "en su rampa": 70.8,
             "la coge de la rampa": 77.7, "chip leído": 88.1, "en la salida": 98.7},
            {"caja en la cinta": 0, "caja esperando": 6.0, "la caja vuelve": 24.0, "caja en la horquilla": 25.9}],
}

# Momento que falta: (estación, qué puede haber pasado, desde qué momento mirar las fotos)
CAUSAS = {
  "la coge": ("Robot", "no ha ido a por la pieza de la entrada", "pieza en la entrada"),
  "color leído": ("Robot", "la ventosa no la ha cogido bien, o se ha caído antes del sensor de color", "pieza en la entrada"),
  "caja en la cinta": ("Robot", "se ha caído antes del lector del chip o no se ha leído, o el almacén no ha sacado la caja", "color leído"),
  "caja esperando": ("Almacén", "la caja no ha llegado al final de la cinta", "caja en la cinta"),
  "la deja en la caja": ("Robot", "no ha soltado la pieza en la caja", "caja esperando"),
  "la caja vuelve": ("Almacén", "la cinta no ha devuelto la caja", "caja esperando"),
  "caja en la horquilla": ("Almacén", "la caja se ha quedado a medias en la cinta", "la caja vuelve"),
  "la coge del almacén": ("Robot", "no ha ido a por la pieza del almacén", "caja esperando"),
  "la deja en el horno": ("Robot", "se ha parado con la pieza camino del horno", "la coge del almacén"),
  "entra al horno": ("Robot", "la ventosa no la ha cogido bien o se ha caído camino del horno (o la caja venía vacía)", "la coge del almacén"),
  "horneando": ("Horno", "la bandeja no ha llegado a entrar", "entra al horno"),
  "sale del horno": ("Horno", "la bandeja no ha salido", "horneando"),
  "brazo la coge": ("Horno", "el brazo del horno no ha llegado a cogerla", "sale del horno"),
  "brazo la deja": ("Horno", "el brazo del horno se ha parado a medio camino", "brazo la coge"),
  "fresando": ("Horno", "la mesa giratoria no ha llegado a la fresa", "brazo la deja"),
  "a la cinta": ("Horno", "la mesa giratoria no ha llegado a la cinta", "fresando"),
  "entra a clasificar": ("Horno", "el brazo del horno la ha perdido, o se ha atascado entre la mesa y la cinta", "brazo la coge"),
  "llega a los cilindros": ("Clasificadora", "se ha atascado en la cinta o en el sensor de color", "entra a clasificar"),
  "en su rampa": ("Clasificadora", "el cilindro no la ha empujado bien, o no se ha reconocido el color", "llega a los cilindros"),
  "la coge de la rampa": ("Robot", "no ha ido a por la pieza de la rampa", "en su rampa"),
  "chip leído": ("Robot", "la ventosa no la ha cogido bien de la rampa, o se ha caído antes del lector del chip", "la coge de la rampa"),
  "en la salida": ("Robot", "se ha caído entre el lector del chip y la salida", "chip leído"),
}


def hora(t):
  return datetime.fromtimestamp(t).strftime("%H:%M:%S")


class Vigia:
  """Se le da cada mensaje con `mensaje` y, de vez en cuando, la hora con `mirar`. Los dos devuelven los fallos nuevos."""

  def __init__(self):
    self.entra, self.caja = (Flanco(*HITOS[tipo][n][:2]) for tipo, n in (("guardar", "pieza en la entrada"), ("pedir", "caja en la cinta")))
    self.previo, self.ciclo, self.numero = {}, None, 0

  def _empezar(self, tipo, topic):
    self.numero += 1
    vigilantes = {n: [Flanco(t, cond), vez] for n, (t, cond, vez) in HITOS[tipo].items()}
    for t, p in self.previo.items():
      if t != topic:                # el mensaje que abre el ciclo sí tiene que contar como cambio
        for f, _ in vigilantes.values():
          f.mirar(t, p, True)
    self.ciclo = {"tipo": tipo, "numero": self.numero, "con_caja": tipo == "pedir", "t": {}, "vigilantes": vigilantes, "avisado": False}

  def mensaje(self, t, topic, p, retenido):
    if not topic.startswith("dt/") or not isinstance(p, dict):
      return []
    fallos, nuevo = self.mirar(t), None
    if self.entra.mirar(topic, p, retenido):
      nuevo = "guardar"
    elif self.caja.mirar(topic, p, retenido):
      if self.ciclo and self.ciclo["tipo"] == "guardar" and not self.ciclo["con_caja"]:
        self.ciclo["con_caja"] = True
      else:
        nuevo = "pedir"
    if nuevo:
      fallos += self.mirar(t, otra_pieza=True)
      self._empezar(nuevo, topic)
    self.previo[topic] = p
    if self.ciclo:
      for n, v in self.ciclo["vigilantes"].items():
        if v[0].mirar(topic, p, retenido):
          v[1] -= 1
          if v[1] == 0:
            self.ciclo["t"][n] = t
    return fallos

  def mirar(self, ahora, otra_pieza=False):
    c = self.ciclo
    if not c or c["avisado"]:
      return []
    for cadena in HABITUAL[c["tipo"]]:
      vistos = [n for n in cadena if n in c["t"]]
      if not vistos or vistos[-1] == list(cadena)[-1]:
        continue
      ultimo = vistos[-1]
      falta = list(cadena)[list(cadena).index(ultimo) + 1]
      normal = cadena[falta] - cadena[ultimo]
      if otra_pieza or ahora - c["t"][ultimo] > FACTOR * normal + MARGEN_S:
        c["avisado"] = True         # uno por pieza: lo que venga detrás es consecuencia
        estacion, causa, desde = CAUSAS[falta]
        t_ultimo = c["t"][ultimo]
        return [{"t": ahora, "pieza": c["numero"], "tipo": c["tipo"], "ultimo": ultimo, "t_ultimo": t_ultimo, "falta": falta,
                 "normal": normal, "estacion": estacion, "causa": causa, "otra_pieza": otra_pieza,
                 "desde": min(c["t"].get(desde, t_ultimo), t_ultimo) - 1, "hasta": min(ahora, t_ultimo + normal + 5),
                 "momentos": sorted(c["t"].items(), key=lambda x: x[1])}]
    return []


def texto(f):
  por = "Ha empezado otra pieza sin que esta acabara." if f["otra_pieza"] else \
        "Lo normal son {:.0f} s y han pasado {:.0f}.".format(f["normal"], f["t"] - f["t_ultimo"])
  return "\n".join([
    "FALLO en la pieza {} ({}), estación: {}".format(f["pieza"], "al guardarla" if f["tipo"] == "guardar" else "al pedirla", f["estacion"]),
    "  Lo último que se vio: «{}», a las {}".format(f["ultimo"], hora(f["t_ultimo"])),
    "  No ha llegado: «{}». {}".format(f["falta"], por),
    "  Puede ser que: {}. O que el programa se haya parado.".format(f["causa"]),
    "  Mirar las imágenes de {} a {}".format(hora(f["desde"]), hora(f["hasta"]))])


# --- Fotos ----------------------------------------------------------------------
# Se llaman <de dónde>_AAAAMMDD_HHMMSS_mmm.jpg, con la hora del PC.

def nombre_foto(origen, t):
  return "{}_{}.jpg".format(origen, datetime.fromtimestamp(t).strftime("%Y%m%d_%H%M%S_%f")[:-3])


def fotos_entre(carpeta, desde, hasta):
  """{origen: [(segundos, ruta)]}"""
  salida = {}
  for ruta in sorted(Path(carpeta).glob("*_*_*_*.jpg")):
    origen, _, cuando = ruta.stem.partition("_")
    try:
      t = datetime.strptime(cuando + "000", "%Y%m%d_%H%M%S_%f").timestamp()
    except ValueError:
      continue
    if desde <= t <= hasta:
      salida.setdefault(origen, []).append((t, ruta))
  return salida


def repartidas(lista, n):
  if len(lista) <= n:
    return lista
  return [lista[round(i * (len(lista) - 1) / (n - 1))] for i in range(n)]


def hoja(f, carpeta, salida, columnas=4, filas=2):
  """Una imagen con las fotos del rato del fallo, con su hora y lo último que se había visto. False si no hay fotos."""
  from PIL import Image, ImageDraw, ImageFont, ImageOps, UnidentifiedImageError
  grupos = fotos_entre(carpeta, f["desde"], f["hasta"])
  if not grupos:
    return False
  try:
    letra = ImageFont.truetype("arial.ttf", 15)
  except OSError:
    letra = ImageFont.load_default()
  ancho, alto, pie = 400, 300, 24
  vinetas = []
  for origen, lista in sorted(grupos.items()):
    for t, ruta in repartidas(lista, columnas * filas):
      try:
        with Image.open(ruta) as im:
          im = ImageOps.contain(im.convert("RGB"), (ancho, alto))   # las de la planta son pequeñas: se agrandan
      except (OSError, UnidentifiedImageError):
        continue                    # una foto a medias no estropea la hoja
      antes = [n for n, tn in f["momentos"] if tn <= t]
      vinetas.append((im, "{}  {}  {}".format(origen, hora(t), antes[-1] if antes else "")))
  if not vinetas:
    return False
  cabecera = 30
  total = -(-len(vinetas) // columnas)
  lienzo = Image.new("RGB", (columnas * ancho, cabecera + total * (alto + pie)), "white")
  d = ImageDraw.Draw(lienzo)
  d.text((8, 6), "Pieza {}. Falta «{}» tras «{}» ({})".format(f["pieza"], f["falta"], f["ultimo"], hora(f["t_ultimo"])), fill="black", font=letra)
  for i, (im, rotulo) in enumerate(vinetas):
    x, y = i % columnas * ancho, cabecera + i // columnas * (alto + pie)
    lienzo.paste(im, (x, y))
    d.text((x + 6, y + alto + 3), rotulo, fill="black", font=letra)
  lienzo.save(salida, quality=85)
  return True


def guardar_fallo(f, grabacion):
  """Deja el fallo en <grabación>_fallos/: un .txt y, si hay fotos, la hoja. Devuelve la ruta que conviene abrir."""
  grabacion = Path(grabacion)
  carpeta = grabacion.with_name(grabacion.stem + "_fallos")
  carpeta.mkdir(exist_ok=True)
  base = carpeta / "pieza{:02d}_{}".format(f["pieza"], datetime.fromtimestamp(f["t_ultimo"]).strftime("%H%M%S"))
  nota = base.with_suffix(".txt")
  nota.write_text(texto(f) + "\n", encoding="utf-8")
  try:
    if hoja(f, grabacion.with_name(grabacion.stem + "_fotos"), base.with_suffix(".jpg")):
      return base.with_suffix(".jpg")
  except ImportError:
    print("  (Sin Pillow no se puede hacer la hoja de fotos. Están sueltas en la carpeta _fotos.)")
  return nota


def buscar(ruta):
  """Los fallos de una grabación ya hecha."""
  vigia, fallos = Vigia(), []
  for m in leer_traza(ruta)[1]:
    fallos += vigia.mensaje(m["t_pc"], m["topic"], m["payload"], m["retain"])
    fallos += vigia.mirar(m["t_pc"])
  return fallos, vigia


def main(argv=None):
  p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
  p.add_argument("grabacion")
  a = p.parse_args(argv)
  if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")
  fallos, vigia = buscar(a.grabacion)
  for f in fallos:
    print("{}\n  Guardado en {}\n".format(texto(f), guardar_fallo(f, a.grabacion)))
  print("{} piezas y {} fallos.".format(vigia.numero, len(fallos)))
  return 1 if fallos else 0


if __name__ == "__main__":
  sys.exit(main())
