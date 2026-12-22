"""Ciclo del MPO: tiempos de la planta virtual frente a las tres grabaciones reales (M3).

Primera comprobación, no el informe de validación (eso es M6). Compara cada tramo de un ciclo:
- Real: `dt/mpo/*` y `dt/sld/*` de Unity/Assets/DatosSimulacion/datosPieza{Blanca,Roja,Azul}.json
  (planta real, 2026-07-29). El TXT publica cada ~0,2 s: cada tiempo tiene ± 0,2 s.
- Virtual: `vio/txt3/*`, `vio/txt4/*` y `vio/txt5/*`, escuchados en directo.

Uso (Unity en Play y `run_virtual.py --estacion mpo+sld` en marcha):
  py -3.12 virtual/validacion/ciclo_mpo.py            escucha y, al meter una pieza (tecla 4, 5 o 6), mide el ciclo
  py -3.12 virtual/validacion/ciclo_mpo.py --solo-real  enseña solo los tiempos reales
"""

import argparse
import json
import statistics
import sys
import threading
import time
from pathlib import Path

DATOS = Path(__file__).resolve().parents[2] / "Unity" / "Assets" / "DatosSimulacion"

# (nombre, evento inicial, evento final)
TRAMOS = [
  ("puerta abre -> bandeja empieza a entrar", "puerta", "entra+"),
  ("bandeja adentro", "entra+", "entra-"),
  ("brazo al horno", "al_horno+", "al_horno-"),
  ("bandeja afuera", "sale+", "sale-"),
  ("brazo con la pieza a la mesa", "a_mesa+", "a_mesa-"),
  ("mesa a la fresa", "a_fresa+", "a_fresa-"),
  ("mesa a la cinta", "a_cinta+", "a_cinta-"),
  ("cinta ON -> pieza en I4", "cinta", "I4"),
  ("pieza en I4 -> pieza en I1 de la SLD", "I4", "I1_SLD"),
  ("CICLO: puerta abre -> I4", "puerta", "I4"),
]


class Eventos:
  """Apunta la primera vez que pasa cada cosa después de abrir la puerta con una pieza."""

  def __init__(self):
    self.t = {}
    self.estado = {}

  def senal(self, nombre, valor, t):
    antes = self.estado.get(nombre)
    self.estado[nombre] = valor
    return antes is not None and antes != valor

  def flanco(self, nombre, valor, t, sube=None, baja=None):
    if self.senal(nombre, bool(valor), t):
      evento = sube if valor else baja
      if evento and (evento == "puerta" or "puerta" in self.t):
        self.t.setdefault(evento, t)


def eventos_reales(ruta):
  ev = Eventos()
  for e in json.loads(ruta.read_text(encoding="utf-8"))["eventos"]:
    t, topic, p = e["tiempoRelativoSegundos"], e["topic"], json.loads(e["payloadJson"])
    if topic == "dt/mpo/oven":
      if p["open_door"] and "puerta" not in ev.t and "open_door" not in ev.estado:
        ev.t["puerta"] = t   # la grabación azul empieza con la puerta ya abierta
      ev.flanco("open_door", p["open_door"], t, sube="puerta")
      ev.flanco("m5", p["move2Ref5"], t, "entra+", "entra-")
      ev.flanco("m6", p["move2Ref6"], t, "sale+", "sale-")
    elif topic == "dt/mpo/arm":
      ev.estado.setdefault("m4", False)
      ev.flanco("m4", p["move2Ref4"], t, "al_horno+", "al_horno-")
      ev.flanco("m3", p["move2Ref3"], t, "a_mesa+", "a_mesa-")
    elif topic == "dt/mpo/turntable":
      ev.estado.setdefault("m10", False)
      ev.flanco("m10", p["move2Ref10"], t, "a_fresa+", "a_fresa-")
      ev.flanco("m9", p["move2Ref9"], t, "a_cinta+", "a_cinta-")
    elif topic == "dt/mpo/belt":
      ev.estado.setdefault("cinta", False)
      ev.flanco("cinta", p["active"], t, sube="cinta")
      ev.flanco("I4", p["exit_sensor"], t, sube="I4")
    elif topic == "dt/sld/belt":
      ev.flanco("I1", p["entry_sensor"], t, sube="I1_SLD")
  return ev.t


class EscuchaVirtual:
  def __init__(self, broker, puerto):
    import paho.mqtt.client as mqtt
    from paho.mqtt.enums import CallbackAPIVersion
    self.ev = Eventos()
    self.fin = threading.Event()
    self._mesa = None    # a dónde gira la mesa: primero a la fresa, después a la cinta
    self.cliente = mqtt.Client(callback_api_version=CallbackAPIVersion.VERSION2)
    self.cliente.on_connect = lambda c, *a: c.subscribe("vio/#")
    self.cliente.on_message = self._mensaje
    self.cliente.connect(broker, puerto)
    self.cliente.loop_start()

  def _mensaje(self, _c, _u, m):
    t, p, ev = time.monotonic(), json.loads(m.payload), self.ev

    def gira(motor, sentido):
      return p[motor]["running"] and p[motor]["speed"] > 0 and p[motor]["dir"] == sentido

    if m.topic == "vio/txt3/in":
      ev.estado["pieza"] = p["I5"]
    elif m.topic == "vio/txt3/out":
      # La puerta también se abre en moveRefMPO, sin pieza: ese no cuenta.
      if ev.estado.get("pieza") or "puerta" in ev.t:
        ev.flanco("O7", p["O7"], t, sube="puerta")
      else:
        ev.estado["O7"] = p["O7"]
      if "puerta" not in ev.t and ev.estado.get("pieza") and p["O7"]:
        ev.t["puerta"] = t
      ev.flanco("m5", gira("M1", "CW"), t, "entra+", "entra-")
      ev.flanco("m6", gira("M1", "CCW"), t, "sale+", "sale-")
      ev.flanco("m4", gira("M2", "CW"), t, "al_horno+", "al_horno-")
      ev.flanco("m3", gira("M2", "CCW"), t, "a_mesa+", "a_mesa-")
    elif m.topic == "vio/txt4/out":
      nombres = ("a_fresa+", "a_fresa-") if "a_fresa-" not in ev.t else ("a_cinta+", "a_cinta-")
      ev.flanco("mesa", gira("M1", "CW"), t, *nombres)
      ev.flanco("cinta", gira("M3", "CW"), t, sube="cinta")
    elif m.topic == "vio/txt4/in":
      ev.flanco("I4", p["I4"], t, sube="I4")
    elif m.topic == "vio/txt5/in":
      ev.flanco("I1", p["I1"], t, sube="I1_SLD")
      if "I1_SLD" in ev.t:
        self.fin.set()


def duracion(ev, ini, fin):
  return ev[fin] - ev[ini] if ini in ev and fin in ev else None


def tabla(virtual):
  reales = [eventos_reales(DATOS / "datosPieza{}.json".format(c)) for c in ("Blanca", "Roja", "Azul")]
  print("\n{:42s} {:>24s} {:>7s} {:>8s} {:>7s}".format("Tramo (s)", "real: blanca roja azul", "media", "virtual", "dif."))
  peor = 0.0
  for nombre, ini, fin in TRAMOS:
    r = [duracion(ev, ini, fin) for ev in reales]
    buenos = [x for x in r if x is not None]
    media = statistics.mean(buenos) if buenos else None
    v = duracion(virtual, ini, fin) if virtual else None
    dif = v - media if v is not None and media is not None else None
    # Criterio de tiempos de D011: 10 % o 2 x 0,2 s, lo que sea mayor.
    cumple = "" if dif is None else ("OK" if abs(dif) <= max(0.1 * media, 0.4) else "NO")
    print("{:42s} {:>24s} {:>7s} {:>8s} {:>7s} {}".format(
      nombre, " ".join("  -  " if x is None else "{:5.2f}".format(x) for x in r),
      "-" if media is None else "{:.2f}".format(media), "-" if v is None else "{:.2f}".format(v),
      "-" if dif is None else "{:+.2f}".format(dif), cumple))
    peor = max(peor, 0 if cumple != "NO" else 1)
  return peor


def main(argv=None):
  sys.stdout.reconfigure(encoding="utf-8")
  p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
  p.add_argument("--broker", default="localhost")
  p.add_argument("--puerto", type=int, default=1883)
  p.add_argument("--segundos", type=float, default=90, help="tiempo máximo de escucha")
  p.add_argument("--solo-real", action="store_true")
  a = p.parse_args(argv)
  if a.solo_real:
    return int(tabla(None))
  escucha = EscuchaVirtual(a.broker, a.puerto)
  print("Escuchando. Mete una pieza en el horno (tecla 4, 5 o 6 en Unity).", flush=True)
  if not escucha.fin.wait(a.segundos):
    print("El ciclo no ha terminado en {:.0f} s. Eventos vistos: {}".format(a.segundos, sorted(escucha.ev.t)))
  escucha.cliente.loop_stop()
  return int(max(tabla(escucha.ev.t), 0 if escucha.fin.is_set() else 1))


if __name__ == "__main__":
  sys.exit(main())
