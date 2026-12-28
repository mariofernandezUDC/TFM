"""Cámara y semáforo (SSC): el programa original contra una planta falsa, sin Unity.

Necesita Mosquitto. La planta falsa son los dos ejes de la cámara, y responde a
`run_virtual.py --estacion ssc`: busca la referencia, mira al almacén y obedece dos órdenes. Tarda unos 10 s.

No se puede ejecutar con Unity en Play: los dos publicarían en vio/txt0/in.

Uso:  py -3.12 -m unittest discover -s virtual/tests -p "test_ssc.py" -v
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

from maqueta_manual import reloj_de_1_ms        # noqa: E402
from run_virtual import TOPIC_CAMARA            # noqa: E402
from test_encoder import EjeEncoder             # noqa: E402
from test_hito1 import BROKER, PUERTO, broker_disponible   # noqa: E402


class CamaraFalsa:
  RAPIDEZ = 4

  def __init__(self):
    import paho.mqtt.client as mqtt
    from paho.mqtt.enums import CallbackAPIVersion
    v = 170 * self.RAPIDEZ
    self.giro, self.inclinacion, self.out = EjeEncoder(925, v, v), EjeEncoder(100, v, v), None
    self._fin = threading.Event()
    self.cliente = mqtt.Client(callback_api_version=CallbackAPIVersion.VERSION2, client_id="ssc-falsa-" + uuid.uuid4().hex[:8])
    self.cliente.on_connect = lambda c, *a: c.subscribe("vio/txt0/out")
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
      if self.out:
        self.giro.avanzar(self.out["M1"], dt)
        self.inclinacion.avanzar(self.out["M2"], dt)
      self.cliente.publish("vio/txt0/in", json.dumps({
        "I1": self.giro.pos <= 0, "I2": self.inclinacion.pos <= 0, "I3": 5300, "I8": False,
        "C1": self.giro.imagen(), "C2": self.inclinacion.imagen()}))
      time.sleep(0.01)

  def en(self, giro, inclinacion):
    # La referencia de la cámara es el propio final de carrera: el eje se pasa un poco, y a esta velocidad, unos 20 pasos.
    return abs(self.giro.pos - giro) < 30 and abs(self.inclinacion.pos - inclinacion) < 30

  def parar(self):
    self._fin.set()
    self._hilo.join(1)
    self.cliente.loop_stop()
    self.cliente.disconnect()


@unittest.skipUnless(broker_disponible(), "Mosquitto no responde en {}:{}".format(BROKER, PUERTO))
class TestCamara(unittest.TestCase):

  def test_referencia_almacen_y_ordenes(self):
    planta = CamaraFalsa()
    self.addCleanup(planta.parar)
    proceso = subprocess.Popen(
      [sys.executable, "-W", "ignore", "-u", str(VIRTUAL / "run_virtual.py"), "--estacion", "ssc", "--broker", BROKER, "--puerto", str(PUERTO)],
      stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8",
      env=dict(os.environ, PYTHONIOENCODING="utf-8", PYTHONDONTWRITEBYTECODE="1"))
    self.addCleanup(proceso.stdout.close)
    self.addCleanup(proceso.wait, 5)
    self.addCleanup(proceso.kill)
    salida = []
    threading.Thread(target=lambda: salida.extend(proceso.stdout), daemon=True).start()

    def esperar(que, condicion, segundos=15):
      limite = time.monotonic() + segundos
      while not condicion():
        if time.monotonic() > limite or proceso.poll() is not None:
          self.fail("No llega: {}. Está en {:.0f}, {:.0f}\n{}".format(que, planta.giro.pos, planta.inclinacion.pos, "".join(salida[-30:])))
        time.sleep(0.05)

    esperar("mirar al almacén", lambda: "[camara] Lista.\n" in salida and planta.en(1450, 290), 20)
    # Con las demás estaciones sin arrancar, el semáforo original pone amarillo y verde.
    self.assertEqual([planta.out[k] for k in ("O5", "O6", "O7", "O8")], [0, 0, 512, 512])
    planta.cliente.publish(TOPIC_CAMARA, "no es json", qos=1)          # se avisa y se sigue
    planta.cliente.publish(TOPIC_CAMARA, json.dumps({"cmd": "relmove_left", "degree": 20}), qos=1)
    esperar("20° a la izquierda", lambda: planta.en(1250, 290) and planta.giro.fin)
    planta.cliente.publish(TOPIC_CAMARA, json.dumps({"cmd": "home"}), qos=1)
    esperar("centro", lambda: planta.en(925, 425))


if __name__ == "__main__":
  unittest.main(verbosity=2)
