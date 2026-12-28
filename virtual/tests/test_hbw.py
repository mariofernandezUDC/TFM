"""Almacén (HBW): el HBW.py original guarda y saca una pieza, sin Unity.

- TestPedido: sin broker. Qué mensajes acepta el VGR fingido.
- TestCicloHBW: necesita Mosquitto. La planta falsa de test_encoder.py, con una cinta y las cajas,
  responde a `run_virtual.py --estacion hbw`. Guarda una pieza blanca y la vuelve a sacar. Los ejes van
  6 veces más rápido que los reales, para que tarde ~45 s: los tiempos se miran en Unity, no aquí.

No se puede ejecutar con Unity en Play: los dos publicarían en vio/txt1/in.

Uso:  py -3.12 -m unittest discover -s virtual/tests -p "test_hbw.py" -v
"""

import json
import os
import subprocess
import sys
import threading
import time
import unittest
from pathlib import Path

VIRTUAL = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(VIRTUAL))
sys.path.insert(0, str(Path(__file__).resolve().parent))

import vgr_fingido                              # noqa: E402
from maqueta_manual import reloj_de_1_ms        # noqa: E402
from test_encoder import EjeEncoder, PlantaHBW  # noqa: E402
from test_hito1 import BROKER, PUERTO, broker_disponible   # noqa: E402


class TestPedido(unittest.TestCase):

  def test_pedidos(self):
    self.assertEqual(vgr_fingido.leer_pedido(b'{"accion": "guardar", "color": "RED"}'), ("guardar", "RED"))
    for malo in (b"", b"[]", b"3", b'{"accion": "guardar"}', b'{"accion": "tirar", "color": "RED"}',
                 b'{"accion": "sacar", "color": "GREEN"}', b'{"accion": "sacar", "color": ["RED"]}'):
      self.assertIsNone(vgr_fingido.leer_pedido(malo), malo)


class PlantaAlmacen(PlantaHBW):
  """Añade a los ejes la cinta y las cajas. Una caja está en un hueco (x, y), en "horquilla" o en "cinta"."""

  RAPIDEZ = 6
  APOYOS = {(x, y) for x in (750, 1360, 1965) for y in (70, 435, 845)}
  CINTA = (0, 710)

  def __init__(self):
    self.cajas = set(self.APOYOS)
    self.horquilla_lleva = False
    self.cinta = None                # posición de la caja: 0 = dentro (I4), 1 = fuera (I1)
    self.eventos = []
    super().__init__()
    self.x = EjeEncoder(300, 167.2 * self.RAPIDEZ, 189.3 * self.RAPIDEZ)
    self.y = EjeEncoder(200, 190.6 * self.RAPIDEZ, 156.2 * self.RAPIDEZ)

  def _bucle(self):
    reloj_de_1_ms()
    antes = time.perf_counter()
    while not self._fin.is_set():
      ahora = time.perf_counter()
      dt, antes = ahora - antes, ahora
      o = self.out
      if o:
        y0 = self.y.pos
        self.x.avanzar(o["M2"], dt)
        self.y.avanzar(o["M4"], dt)
        if o["M3"]["running"]:
          self.horquilla += (1 if o["M3"]["dir"] == "CW" else -1) * dt / 0.5
          self.horquilla = min(1.0, max(0.0, self.horquilla))
        if self.horquilla >= 1:
          self._traspasar(y0, self.y.pos)
        if self.cinta is not None and o["M1"]["running"]:
          self.cinta = min(1.0, max(0.0, self.cinta + (1 if o["M1"]["dir"] == "CW" else -1) * dt / 0.8))
      self.cliente.publish("vio/txt1/in", json.dumps({
        "I1": self.cinta is not None and self.cinta > 0.9, "I4": self.cinta is not None and self.cinta < 0.1,
        "I5": self.x.pos <= 0, "I6": self.horquilla <= 0, "I7": self.horquilla >= 1, "I8": self.y.pos <= 0,
        "C2": self.x.imagen(), "C4": self.y.imagen()}))
      time.sleep(0.01)

  def _traspasar(self, antes, ahora):
    """Subir por delante de un apoyo coge la caja, y bajar la deja (0 es arriba: subir es restar)."""
    for x, y in self.APOYOS | {self.CINTA}:
      if abs(self.x.pos - x) > 20:
        continue
      en_cinta, medio = (x, y) == self.CINTA, y - 20
      hay = self.cinta is not None and self.cinta < 0.1 if en_cinta else (x, y) in self.cajas
      if antes >= medio > ahora and hay and not self.horquilla_lleva:
        self.horquilla_lleva = True
        self.cinta, self.cajas = (None, self.cajas) if en_cinta else (self.cinta, self.cajas - {(x, y)})
        self.eventos.append(("coge", "cinta" if en_cinta else (x, y)))
      elif antes < medio <= ahora and self.horquilla_lleva and not hay:
        self.horquilla_lleva = False
        if en_cinta:
          self.cinta = 0.0
        else:
          self.cajas = self.cajas | {(x, y)}
        self.eventos.append(("deja", "cinta" if en_cinta else (x, y)))


@unittest.skipUnless(broker_disponible(), "Mosquitto no responde en {}:{}".format(BROKER, PUERTO))
class TestCicloHBW(unittest.TestCase):

  def test_guardar_y_sacar(self):
    planta = PlantaAlmacen()
    self.addCleanup(planta.parar)
    proceso = subprocess.Popen(
      [sys.executable, "-u", str(VIRTUAL / "run_virtual.py"), "--estacion", "hbw", "--broker", BROKER, "--puerto", str(PUERTO)],
      stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8",
      env=dict(os.environ, PYTHONIOENCODING="utf-8", PYTHONDONTWRITEBYTECODE="1"))
    self.addCleanup(proceso.stdout.close)
    self.addCleanup(proceso.wait, 5)
    self.addCleanup(proceso.kill)
    limite = threading.Timer(85, proceso.kill)
    limite.start()
    self.addCleanup(limite.cancel)

    # El tercero no se puede atender: ya no queda ninguna blanca.
    pedidos = [("sacar", "RED"), ("guardar", "WHITE"), ("sacar", "WHITE"), ("sacar", "WHITE")]
    salida, resultados = [], []
    for linea in proceso.stdout:
      salida.append(linea)
      if "virtual en marcha" in linea:
        time.sleep(1)                  # que el VGR fingido se haya suscrito
        for accion, color in pedidos:
          planta.cliente.publish(vgr_fingido.TOPIC, json.dumps({"accion": accion, "color": color}), qos=1)
      if linea.startswith("[VGR fingido]"):
        resultados.append(linea[14:].split(" en ")[0].strip() if "hecho" in linea else linea[14:].strip())
        if resultados.count("No hay ninguna pieza WHITE en el almacén."):
          break
    self.assertEqual(resultados, [
      "No hay ninguna pieza RED en el almacén.", "guardar WHITE", "guardar WHITE: hecho",
      "sacar WHITE", "sacar WHITE: hecho", "No hay ninguna pieza WHITE en el almacén."], "".join(salida[-20:]))
    # En cada pedido la caja sale de su hueco, pasa por la cinta y vuelve al mismo hueco.
    viaje = [("coge", (750, 70)), ("deja", "cinta"), ("coge", "cinta"), ("deja", (750, 70))]
    self.assertEqual(planta.eventos, viaje * 2)
    self.assertEqual(planta.cajas, PlantaAlmacen.APOYOS)


if __name__ == "__main__":
  unittest.main(verbosity=2)
