"""Motores con encoder en la librería virtual (D006.10), con Axes1Ref.py y HBW_AxesNRef.py originales.

- TestOrden y TestMensaje: sin broker. Reglas del contador y de las órdenes.
- TestEjesHBW: necesita Mosquitto. Una planta falsa con los dos ejes del HBW responde a
  tests/programas/ejes_hbw.py: referencia, tres huecos, cinta y vuelta. Tarda ~35 s.
  Las velocidades salen de las grabaciones reales (dt/hbw/pos, 2026-07): no son las definitivas.

Uso:  py -3.12 -m unittest discover -s virtual/tests -p "test_encoder.py" -v
"""

import json
import os
import subprocess
import sys
import threading
import time
import unittest
import uuid
from pathlib import Path

VIRTUAL = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(VIRTUAL))
sys.path.insert(0, str(Path(__file__).resolve().parent))

from fischertechnik import dispositivos as d   # noqa: E402
from fischertechnik import vio                  # noqa: E402
from maqueta_manual import reloj_de_1_ms        # noqa: E402
from test_hito1 import BROKER, PUERTO, broker_disponible   # noqa: E402
from test_vio import _ClienteFalso              # noqa: E402


class _ConEje(unittest.TestCase):

  def setUp(self):
    self.enlace = vio.EnlaceVio(1)
    self.enlace._cliente = _ClienteFalso()
    c = d.Controlador(1, self.enlace)
    self.motor, self.contador = d.EncoderMotorVirtual(c, 2), d.EncoderMotorCounter(c, 2)
    self.contador.set_motor(self.motor)
    self.planta(0, 0, False)

  def planta(self, count, orden, fin):
    self.enlace.procesar_entrada(json.dumps({"C2": {"count": count, "orden": orden, "fin": fin}}))

  def out(self):
    return self.enlace._cliente.publicados[-1][1]["M2"]


class TestOrden(_ConEje):

  def test_set_distance_arranca_y_acaba_cuando_lo_dice_la_planta(self):
    self.planta(750, self.motor._orden, True)          # acaba de terminar el movimiento anterior
    self.motor.set_speed(512, "CW")
    self.motor.set_distance(300)
    orden = self.out()["orden"]
    self.assertEqual(self.out(), {"speed": 512, "dir": "CW", "running": True, "distance": 300, "orden": orden})
    # La planta aún no ha visto la orden: su «fin» y su cuenta son del movimiento anterior.
    self.assertTrue(self.motor.is_running())
    self.assertEqual(self.contador.get_count(), 0)
    self.planta(120, orden, False)
    self.assertTrue(self.motor.is_running())
    self.assertEqual(self.contador.get_count(), 120)
    self.planta(300, orden, True)
    self.assertFalse(self.motor.is_running())
    self.assertFalse(self.out()["running"])
    self.assertEqual(self.contador.get_count(), 300)   # la cuenta se conserva hasta el siguiente

  def test_dos_movimientos_iguales_son_ordenes_distintas(self):
    self.motor.set_distance(40)
    primera = self.out()["orden"]
    self.planta(40, primera, True)
    self.assertFalse(self.motor.is_running())
    self.motor.set_distance(40)
    self.assertNotEqual(self.out()["orden"], primera)
    self.assertTrue(self.motor.is_running())

  def test_start_sync_no_para_hasta_stop_sync(self):
    self.motor.start_sync()
    self.assertIsNone(self.out()["distance"])
    self.planta(5000, self.out()["orden"], False)
    self.assertTrue(self.motor.is_running())
    self.motor.stop_sync()
    self.assertFalse(self.motor.is_running())
    self.assertEqual(self.contador.get_count(), 5000)


class TestMensaje(_ConEje):

  def test_contador_mal_formado_se_descarta(self):
    self.planta(7, self.motor._orden, False)
    for malo in (7, {"count": 7}, {"count": -1, "orden": 1, "fin": False}, {"count": True, "orden": 1, "fin": False},
                 {"count": 8, "orden": 1, "fin": 0}, {"count": 8.5, "orden": 1, "fin": False}):
      self.enlace.procesar_entrada(json.dumps({"C2": malo}))
    self.assertEqual(self.contador.get_count(), 7)

  def test_la_sld_no_cambia(self):
    """El M1 de la SLD es de encoder pero sin contador: su imagen es la de siempre."""
    motor = d.EncoderMotorVirtual(d.Controlador(5, vio.EnlaceVio(5)), 1)
    motor.start()
    self.assertEqual(motor.valor_vio(), {"speed": 0, "dir": "CW", "running": True})
    with self.assertRaises(NotImplementedError):
      motor.set_distance(10)

  def test_controlador_tonto_no_se_queda_esperando(self):
    c = d.Controlador(2)
    motor, contador = d.EncoderMotorVirtual(c, 1), d.EncoderMotorCounter(c, 1)
    contador.set_motor(motor)
    motor.set_distance(100)
    self.assertFalse(motor.is_running())
    self.assertEqual(contador.get_count(), 0)


class EjeEncoder:
  """Eje falso: cuenta pasos y para solo al llegar a la distancia pedida, como el firmware del TXT."""

  def __init__(self, inicio, vel_mas, vel_menos):
    self.pos, self.vel = float(inicio), {"CW": vel_mas, "CCW": vel_menos}   # pasos/s a 512
    self.orden, self.cuenta, self.fin = 0, 0.0, False

  def avanzar(self, m, dt):
    if m["orden"] != self.orden:
      self.orden, self.cuenta, self.fin = m["orden"], 0.0, False
    if not m["running"] or self.fin:
      return
    paso = self.vel[m["dir"]] * m["speed"] / 512 * dt
    if m["distance"] is not None and self.cuenta + paso >= m["distance"]:
      paso, self.fin = m["distance"] - self.cuenta, True
    self.cuenta += paso
    self.pos += paso if m["dir"] == "CW" else -paso

  def imagen(self):
    return {"count": round(self.cuenta), "orden": self.orden, "fin": self.fin}


class PlantaHBW:
  """Los dos ejes con encoder y la horquilla (0 = dentro, 1 = fuera). El final de carrera está en 0."""

  def __init__(self):
    import paho.mqtt.client as mqtt
    from paho.mqtt.enums import CallbackAPIVersion
    self.x, self.y = EjeEncoder(300, 167.2, 189.3), EjeEncoder(200, 190.6, 156.2)
    self.horquilla, self.out = 0.5, None
    self.traza = []              # (t, x, y) para la gráfica
    self._fin = threading.Event()
    self.cliente = mqtt.Client(callback_api_version=CallbackAPIVersion.VERSION2,
                               client_id="hbw-falso-" + uuid.uuid4().hex[:8])
    self.cliente.on_connect = lambda c, *a: c.subscribe("vio/txt1/out")
    self.cliente.on_message = lambda _c, _u, m: setattr(self, "out", json.loads(m.payload))
    self.cliente.connect(BROKER, PUERTO)
    self.cliente.loop_start()
    self._hilo = threading.Thread(target=self._bucle, daemon=True)
    self._hilo.start()

  def _bucle(self):
    reloj_de_1_ms()
    antes = time.perf_counter()
    while not self._fin.is_set():
      ahora = time.perf_counter()
      dt, antes = ahora - antes, ahora
      o = self.out
      if o:
        self.x.avanzar(o["M2"], dt)
        self.y.avanzar(o["M4"], dt)
        if o["M3"]["running"]:
          self.horquilla += (1 if o["M3"]["dir"] == "CW" else -1) * dt / 0.5
          self.horquilla = min(1.0, max(0.0, self.horquilla))
      self.traza.append((ahora, self.x.pos, self.y.pos))
      self.cliente.publish("vio/txt1/in", json.dumps({
        "I1": False, "I4": False, "I5": self.x.pos <= 0, "I6": self.horquilla <= 0, "I7": self.horquilla >= 1,
        "I8": self.y.pos <= 0, "C2": self.x.imagen(), "C4": self.y.imagen()}))
      time.sleep(0.01)

  def parar(self):
    self._fin.set()
    self._hilo.join(1)
    self.cliente.loop_stop()
    self.cliente.disconnect()


@unittest.skipUnless(broker_disponible(), "Mosquitto no responde en {}:{}".format(BROKER, PUERTO))
class TestEjesHBW(unittest.TestCase):

  def test_recorre_los_huecos_sin_perder_pasos(self):
    planta = PlantaHBW()
    self.addCleanup(planta.parar)
    proceso = subprocess.Popen(
      [sys.executable, "-u", str(Path(__file__).parent / "programas" / "ejes_hbw.py"),
       "--broker", BROKER, "--puerto", str(PUERTO)],
      stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8",
      env=dict(os.environ, PYTHONIOENCODING="utf-8"))
    self.addCleanup(proceso.stdout.close)
    self.addCleanup(proceso.wait, 5)
    self.addCleanup(proceso.kill)
    limite = threading.Timer(70, proceso.kill)
    limite.start()
    self.addCleanup(limite.cancel)

    visto, salida, cero = [], [], None
    for linea in proceso.stdout:
      salida.append(linea)
      if not linea.startswith("POS "):
        continue
      r = json.loads(linea[4:])
      real = (planta.x.pos, planta.y.pos)
      if r["donde"] == "referencia":
        cero = real              # donde se soltó el final de carrera: el 0 de Axes1Ref.py
        for eje in real:
          self.assertTrue(0 < eje < 10, "la referencia ha quedado en {:.1f} pasos".format(eje))
      # Lo que cree el programa y donde está el eje: tiene que cuadrar, y no ir a peor.
      for cree, esta, c in zip(r["abspos"], real, cero):
        self.assertAlmostEqual(esta - c, cree, delta=1, msg="{}: {}".format(r["donde"], r))
      visto.append((r["donde"], r["abspos"], r["s"]))
    self.assertEqual([(n, a) for n, a, _ in visto], [
      ("referencia", [0, 0]), ("Rack A1", [750, 70]), ("Rack B2", [1360, 435]), ("Rack C3", [1965, 845]),
      ("Belt", [0, 710]), ("Rack A1", [750, 70])], "".join(salida[-15:]))
    if os.environ.get("TRAZA_HBW"):
      Path(os.environ["TRAZA_HBW"]).write_text(json.dumps({"traza": planta.traza, "visto": visto}), encoding="utf-8")


if __name__ == "__main__":
  unittest.main(verbosity=2)
