"""MPO: librería virtual con los TXT 3 y 4 (D006.9) y un ciclo entero de MPO.py original, sin Unity.

- TestLazoGlobal: sin broker. Si caducan las entradas de un TXT, ninguno envía `out`.
- TestCicloMPO: necesita Mosquitto. Una planta falsa muy simple (ejes que tardan 0,3 s y una pieza)
  responde a `run_virtual.py --estacion mpo`. Comprueba la secuencia de la nota del MPO. Tarda ~35 s,
  porque las esperas de MPO.py son reales.

No se puede ejecutar el ciclo con Unity en Play: los dos publicarían en vio/txt3/in y vio/txt4/in.

Uso:  py -3.12 -m unittest discover -s virtual/tests -p "test_mpo.py" -v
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


class TestLazoGlobal(unittest.TestCase):

  def setUp(self):
    self.grupo = []
    for n in (3, 4):
      enlace = vio.EnlaceVio(n, grupo=self.grupo)
      enlace._cliente = _ClienteFalso()
      self.grupo.append(enlace)
    self.e3, self.e4 = self.grupo
    self.i1 = d.MiniSwitch(d.Controlador(3, self.e3), 1)
    self.i5 = d.MiniSwitch(d.Controlador(4, self.e4), 5)
    self.brazo = d.MotorVirtual(d.Controlador(3, self.e3), 2)

  def test_si_caduca_el_txt4_el_txt3_tampoco_envia(self):
    self.e3.procesar_entrada(b'{"I1": false}')
    self.brazo.set_speed(512, "CCW")
    self.brazo.start()
    self.assertEqual(self.e3._cliente.publicados, [], "el TXT 3 mueve el brazo sin ver los sensores del TXT 4")

  def test_con_los_dos_frescos_envia(self):
    self.e3.procesar_entrada(b'{"I1": false}')
    self.e4.procesar_entrada(b'{"I5": false}')
    self.brazo.set_speed(512, "CCW")
    self.brazo.start()
    self.assertEqual(self.e3._cliente.publicados[-1][1]["M2"], {"speed": 512, "dir": "CCW", "running": True})

  def test_led_viaja_como_entero(self):
    led = d.Led(d.Controlador(3, self.e3), 8)
    led.set_brightness(512)
    self.assertEqual(led.valor_vio(), 512)


class PlantaFalsa:
  """El MPO mínimo: cada eje va de 0 a 1 en 0,3 s y sus finales de carrera están en los extremos."""

  VEL = 1 / 0.3

  def __init__(self):
    import paho.mqtt.client as mqtt
    from paho.mqtt.enums import CallbackAPIVersion
    self.out = {3: None, 4: None}
    self.eventos = []            # secuencia de lo que hace el programa
    self.bandeja, self.brazo, self.mesa = 0.5, 0.5, 0.5   # a medio camino: moveRefMPO tiene que colocarlos
    self.pieza = None            # None, "bandeja", "cinta" o "fin"
    self._t_cinta = None
    self._fin = threading.Event()
    self.cliente = mqtt.Client(callback_api_version=CallbackAPIVersion.VERSION2,
                               client_id="mpo-falso-" + uuid.uuid4().hex[:8])
    self.cliente.on_connect = lambda c, *a: c.subscribe([("vio/txt3/out", 0), ("vio/txt4/out", 0)])
    self.cliente.on_message = self._recibir
    self.cliente.connect(BROKER, PUERTO)
    self.cliente.loop_start()
    threading.Thread(target=self._bucle, daemon=True).start()

  def _recibir(self, _c, _u, m):
    n, nueva = int(m.topic[7]), json.loads(m.payload)
    vieja, self.out[n] = self.out[n], nueva
    for k, v in nueva.items():
      if vieja is None or vieja[k] == v:
        continue
      if isinstance(v, dict):
        # set_speed() con el motor parado también cambia la imagen, pero no mueve nada.
        if self._signo(v) != self._signo(vieja[k]):
          self.eventos.append("{}{}{}".format(n, k, v["dir"] if v["running"] else " para"))
      else:
        self.eventos.append("{}{} {}".format(n, k, "ON" if v else "OFF"))

  @staticmethod
  def _signo(motor):
    return 0 if not motor["running"] or not motor["speed"] else (1 if motor["dir"] == "CW" else -1)

  def _bucle(self):
    reloj_de_1_ms()
    dt = 0.01
    while not self._fin.is_set():
      h, g = self.out[3], self.out[4]
      if h and g:
        def mover(x, motor):
          return min(1.0, max(0.0, x + self._signo(motor) * self.VEL * dt))
        self.bandeja, self.brazo, self.mesa = mover(self.bandeja, h["M1"]), mover(self.brazo, h["M2"]), mover(self.mesa, g["M1"])
        if self.pieza == "bandeja" and h["O5"]:
          self.pieza = "ventosa"
        if g["M3"]["running"]:
          self._t_cinta = self._t_cinta or time.monotonic()
      en_i4 = self._t_cinta is not None and time.monotonic() - self._t_cinta > 0.5
      self._publicar(3, {"I1": self.bandeja >= 1, "I2": self.bandeja <= 0, "I3": self.brazo >= 1,
                         "I5": self.pieza == "bandeja" and self.bandeja < 0.3})
      self._publicar(4, {"I1": self.mesa <= 0, "I2": abs(self.mesa - 0.6) < 0.1, "I3": self.mesa >= 1,
                         "I4": en_i4, "I5": self.brazo <= 0})
      time.sleep(dt)

  def _publicar(self, n, imagen):
    self.cliente.publish("vio/txt{}/in".format(n), json.dumps(imagen))

  def parar(self):
    self._fin.set()
    self.cliente.loop_stop()
    self.cliente.disconnect()


@unittest.skipUnless(broker_disponible(), "Mosquitto no responde en {}:{}".format(BROKER, PUERTO))
class TestCicloMPO(unittest.TestCase):

  def esperar(self, condicion, timeout, que):
    limite = time.monotonic() + timeout
    while not condicion():
      if time.monotonic() > limite or self.proceso.poll() is not None:
        self.fail("no ha pasado: {}. Eventos: {}".format(que, self.planta.eventos))
      time.sleep(0.02)

  def test_ciclo_completo(self):
    self.planta = PlantaFalsa()
    self.addCleanup(self.planta.parar)
    self.proceso = subprocess.Popen(
      [sys.executable, str(VIRTUAL / "run_virtual.py"), "--estacion", "mpo", "--broker", BROKER, "--puerto", str(PUERTO)],
      stdout=subprocess.DEVNULL, stderr=subprocess.STDOUT, env=dict(os.environ, PYTHONIOENCODING="utf-8"))
    self.addCleanup(self.proceso.wait, 5)
    self.addCleanup(self.proceso.terminate)
    ev = self.planta.eventos

    self.esperar(lambda: "4O8 OFF" in ev, 15, "referencia terminada (compresor apagado)")
    self.assertEqual((self.planta.bandeja, self.planta.brazo, self.planta.mesa), (0, 0, 0))
    time.sleep(0.3)
    ev.clear()
    self.planta.pieza = "bandeja"
    self.esperar(lambda: "4M3 para" in ev, 50, "la cinta de salida para (fin del ciclo)")

    self.assertEqual(ev.count("3O8 ON"), 14, "la luz del horno tiene que encenderse 14 veces")
    # La luz (y lo que hacen a la vez los dos hilos) va aparte: aquí se mira el orden del resto.
    secuencia = [e for e in ev if not e.startswith(("3O8", "3M2CW", "3M2 para", "4M1CCW", "4M1 para"))]
    # openDoor() da estas dos órdenes seguidas a TXT distintos, y cada TXT tiene su conexión: a veces (5 de 600
    # medidas el 2026-12-28) la segunda llega antes. A la planta le da igual, así que valen los dos órdenes.
    if secuencia[:2] == ["3O7 ON", "4O8 ON"]:
      secuencia[:2] = ["4O8 ON", "3O7 ON"]
    self.assertEqual(secuencia, [
      "4O8 ON", "3O7 ON", "3M1CW", "3M1 para", "3O7 OFF",             # puerta, bandeja adentro, puerta
      "3O7 ON", "3M1CCW", "3M1 para",                                 # puerta, bandeja afuera
      "3O6 ON", "3O5 ON", "3O6 OFF", "3M2CCW",                        # coger, brazo a la mesa
      "3O6 ON", "3O5 OFF", "3O6 OFF", "4O8 OFF",                      # soltar, compresor OFF
      "4M1CW", "4M2CW", "4M2CCW", "4M2 para", "4M1CW",                # fresa y a la cinta
      "4O8 ON", "4O7 ON", "4O7 OFF", "4O8 OFF",                       # expulsar
      "4M3CW", "4M3 para"])


if __name__ == "__main__":
  unittest.main(verbosity=2)
