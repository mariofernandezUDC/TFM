"""El grabador de toda la fábrica (día de la maqueta), con las grabaciones reales de julio de 2026.

- TestResumen: sin broker. Qué dice que falta y qué no.
- TestGrabar: necesita Mosquitto. Le repite una grabación real a toda velocidad y comprueba que no se
  pierde nada. Usa topics con prefijo propio: no molesta a Unity ni a la planta. Tarda unos 6 s.

Uso:  py -3.12 -m unittest discover -s virtual/tests -p "test_grabar_fabrica.py" -v
"""

import json
import os
import subprocess
import sys
import tempfile
import time
import unittest
import uuid
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent.parent
sys.path.insert(0, str(RAIZ / "virtual" / "validacion"))
sys.path.insert(0, str(Path(__file__).resolve().parent))

import a_eventos as ae          # noqa: E402
import grabar_fabrica as gf     # noqa: E402
from test_hito1 import BROKER, PUERTO, broker_disponible   # noqa: E402

REAL = json.loads((RAIZ / "Unity/Assets/DatosSimulacion/datosPiezaBlanca.json").read_text(encoding="utf-8"))
MENSAJES = next(v for v in REAL.values() if isinstance(v, list))


class TestResumen(unittest.TestCase):

  def test_un_pedido_real_solo_echa_de_menos_la_entrada_y_la_camara(self):
    c = gf.Cuenta()
    for m in MENSAJES:
      c.apuntar(m["tiempoRelativoSegundos"], m["topic"], False)
    faltan = [x.strip() for x in c.resumen().splitlines() if x.strip().startswith("FALTA")]
    self.assertEqual(len(faltan), 2, faltan)
    self.assertIn("dt/dps/dsi", faltan[0])
    self.assertIn("dt/ssc/camera", faltan[1])

  def test_lo_retenido_no_cuenta(self):
    c = gf.Cuenta()
    c.apuntar(1, "dt/sld/belt", True)
    self.assertIn("NADA", c.resumen())

  def test_la_foto_no_se_guarda(self):
    m = json.loads(gf.linea(1, "i/cam", False, b"x" * 5000))
    self.assertEqual(m["payload"], {"foto_bytes": 5000})


@unittest.skipUnless(broker_disponible(), "Mosquitto no responde en {}:{}".format(BROKER, PUERTO))
class TestGrabar(unittest.TestCase):

  def test_no_se_pierde_ningun_mensaje_y_quedan_las_notas(self):
    import paho.mqtt.client as mqtt
    from paho.mqtt.enums import CallbackAPIVersion
    prefijo = "ensayo-{}/".format(uuid.uuid4().hex[:8])
    with tempfile.TemporaryDirectory() as carpeta:
      proceso = subprocess.Popen(
        [sys.executable, "-u", str(RAIZ / "virtual/validacion/grabar_fabrica.py"), "--nombre", "ensayo", "--broker", BROKER,
         "--puerto", str(PUERTO), "--prefijo", prefijo, "--carpeta", carpeta, "--segundos", "5"],
        stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8",
        env=dict(os.environ, PYTHONIOENCODING="utf-8", PYTHONDONTWRITEBYTECODE="1"))
      self.addCleanup(proceso.kill)
      self.assertIn("Conectado", proceso.stdout.readline())
      time.sleep(0.5)                       # que se haya suscrito
      proceso.stdin.write("entra blanca 1\n")
      proceso.stdin.flush()
      cliente = mqtt.Client(callback_api_version=CallbackAPIVersion.VERSION2)
      cliente.connect(BROKER, PUERTO)
      cliente.loop_start()
      for m in MENSAJES:
        cliente.publish(prefijo + m["topic"], m["payloadJson"], qos=1)
      salida = proceso.stdout.read()        # hasta que acaba solo; stdin sigue abierto, como en una ventana
      proceso.stdout.close()
      proceso.stdin.close()
      self.assertEqual(proceso.wait(5), 0, salida)
      cliente.loop_stop()
      cliente.disconnect()

      archivo = next(Path(carpeta).glob("fabrica_ensayo_*.jsonl"))
      _, grabado = ae.leer_traza(archivo)
      notas = [m["payload"] for m in grabado if m["topic"] == gf.NOTA]
      self.assertEqual(notas, ["entra blanca 1"])
      self.assertEqual([(m["topic"], m["payload"]) for m in grabado if m["topic"] != gf.NOTA],
                       [(m["topic"], json.loads(m["payloadJson"])) for m in MENSAJES])
      self.assertEqual(gf.revisar(archivo).de("Clasificadora (SLD)"), 13)
      self.assertIn("Horno (MPO)", salida)


if __name__ == "__main__":
  unittest.main(verbosity=2)
