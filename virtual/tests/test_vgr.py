"""Robot (VGR): el VGR.py original guarda una pieza y atiende un pedido, sin Unity.

- TestNfc: sin broker. El Nfc.py original contra el lector virtual (nfc_virtual.py).
- TestCicloVGR: necesita Mosquitto. A la planta falsa del almacén (test_hbw.py) se le suma un robot
  falso, que responde a `run_virtual.py --estacion vgr+hbw`. Una pieza roja entra por la DPS, se guarda, se
  pide y acaba en la bandeja del horno. Ejes más rápidos que los reales; tarda ~75 s.

No se puede ejecutar con Unity en Play: los dos publicarían en vio/txt1/in y vio/txt2/in.

Uso:  py -3.12 -m unittest discover -s virtual/tests -p "test_vgr.py" -v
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

import nfc_virtual                              # noqa: E402
import vgr_fingido                              # noqa: E402
from maqueta_manual import reloj_de_1_ms        # noqa: E402
from test_encoder import EjeEncoder             # noqa: E402
from test_hbw import PlantaAlmacen              # noqa: E402
from test_hito1 import BROKER, PUERTO, broker_disponible   # noqa: E402

UID = "04a1b2c3d4e5f6"

PROGRAMA_NFC = """
import json, sys
sys.dont_write_bytecode = True
sys.path[:0] = [{vscode!r}, {virtual!r}]
import run_virtual
run_virtual.definir_niveles_log()
import nfc_virtual
lector = nfc_virtual.Lector()
Nfc = nfc_virtual.instalar(lector)
Nfc.nfc_init()
r = [Nfc.nfc_read_uid()]
lector.recibir('{{"uid": "{uid}"}}')
r += [Nfc.nfc_read_uid(), Nfc.is_cmd_uid()]
Nfc.nfc_write(0, 2, 5, [1.5e9, None, 1.6e9] + [None] * 5)
d = Nfc.nfc_read()
r += [d[:4], d[4][:3]]
lector.recibir('{{"uid": ""}}')
r += [Nfc.nfc_read_uid(), Nfc.nfc_read()[1]]
print("RESULTADO " + json.dumps(r))
"""


class TestNfc(unittest.TestCase):

  def test_escribe_y_lee_el_chip(self):
    """En otro proceso, para no dejar cambiados los módulos de los demás tests."""
    codigo = PROGRAMA_NFC.format(vscode=str(VIRTUAL.parent / "vscode"), virtual=str(VIRTUAL), uid=UID)
    p = subprocess.run([sys.executable, "-W", "ignore", "-c", codigo], capture_output=True, text=True, encoding="utf-8",
                       env=dict(os.environ, PYTHONIOENCODING="utf-8"), timeout=60)
    lineas = [x for x in p.stdout.splitlines() if x.startswith("RESULTADO ")]
    self.assertTrue(lineas, p.stdout + p.stderr)
    self.assertEqual(json.loads(lineas[0][10:]),
                     [None, UID, False, [UID, 0, 2, 5], [1.5e9, 0, 1.6e9], None, None])

  def test_el_primer_intento_falla_como_en_la_maqueta(self):
    """Tarda y falla una vez con cada chip que llega; al repetir va al momento (nfc_virtual.py, valores provisionales)."""
    lector = nfc_virtual.Lector(detectar_s=0.2, primer_intento_s=0.3, falla_el_primero=True)
    for _ in range(2):
      lector.recibir('{"uid": "%s"}' % UID)
      t0 = time.monotonic()
      self.assertEqual(lector.detectar(), UID)
      self.assertEqual(lector.escribir(UID, 4, b"abcd"), 0)
      self.assertGreaterEqual(time.monotonic() - t0, 0.45)
      self.assertEqual(lector.leer(UID, 4, 4, bytearray(4)), -1)
      t0, destino = time.monotonic(), bytearray(4)
      lector.detectar()
      lector.escribir(UID, 4, b"abcd")
      self.assertEqual((lector.leer(UID, 4, 4, destino), destino), (4, b"abcd"))
      self.assertLess(time.monotonic() - t0, 0.1)
      lector.recibir('{"uid": ""}')            # se la llevan y vuelve

  def test_mensajes(self):
    lector = nfc_virtual.Lector()
    lector.recibir(b'{"uid": "%s"}' % UID.encode())
    for malo in (b"", b"[]", b"3", b'{"uid": 7}', b'{"uid": null}', b"{}"):
      lector.recibir(malo)
      self.assertEqual(lector.uid(), UID, malo)
    lector._hora -= nfc_virtual.CADUCA_S + 0.1    # la planta ha callado: no hay chip
    self.assertEqual(lector.uid(), "")


class Almacen(PlantaAlmacen):
  RAPIDEZ = 3           # con 6 volvería a por la caja antes de los 2 s que VGR.py tarda en coger la pieza


class RobotFalso:
  """Tres ejes, la ventosa y una pieza. La pieza está en la entrada, en la ventosa, en la caja de la cinta o en el horno."""

  RAPIDEZ = 6
  SITIOS = {"entrada": (5, 752, 5), "color": (107, 645, 40), "nfc": (180, 643, 230), "horno": (911, 490, 850)}

  def __init__(self, almacen):
    import paho.mqtt.client as mqtt
    from paho.mqtt.enums import CallbackAPIVersion
    self.almacen, r = almacen, self.RAPIDEZ
    self.ejes = [EjeEncoder(445, 159 * r, 178 * r), EjeEncoder(865, 191 * r, 157 * r), EjeEncoder(10, 183 * r, 167 * r)]
    self.pieza, self.recorrido, self.out = "entrada", ["entrada"], None
    self._fin = threading.Event()
    self.cliente = mqtt.Client(callback_api_version=CallbackAPIVersion.VERSION2, client_id="vgr-falso-" + uuid.uuid4().hex[:8])
    self.cliente.on_connect = lambda c, *a: c.subscribe("vio/txt2/out")
    self.cliente.on_message = lambda _c, _u, m: setattr(self, "out", json.loads(m.payload))
    self.cliente.connect(BROKER, PUERTO)
    self.cliente.loop_start()
    self._hilo = threading.Thread(target=self._bucle, daemon=True)
    self._hilo.start()

  def en(self, sitio):
    return all(abs(e.pos - p) < 15 for e, p in zip(self.ejes, self.SITIOS[sitio]))

  def en_la_caja(self, altura):
    g, v, e = (x.pos for x in self.ejes)
    fuera = self.almacen.cinta is not None and self.almacen.cinta > 0.9
    return fuera and abs(g - 1395) < 15 and abs(v - altura) < 15 and abs(e - 158) < 15

  def _pasa_a(self, donde):
    self.pieza = donde
    self.recorrido.append(donde)

  def _bucle(self):
    reloj_de_1_ms()
    antes = time.perf_counter()
    while not self._fin.is_set():
      ahora = time.perf_counter()
      dt, antes = ahora - antes, ahora
      o = self.out
      if o:
        vacio = o["O7"] and o["O8"]
        if vacio and (self.pieza == "entrada" and self.en("entrada") or self.pieza == "caja" and self.en_la_caja(150)):
          self._pasa_a("ventosa")
        elif not vacio and self.pieza == "ventosa":
          self._pasa_a("caja" if self.en_la_caja(20) else "horno" if self.en("horno") else "suelo")
        for eje, m in zip(self.ejes, ("M1", "M2", "M3")):
          eje.avanzar(o[m], dt)
      lleva = self.pieza == "ventosa"
      imagen = {"I{}".format(i + 1): e.pos <= 0 for i, e in enumerate(self.ejes)}
      imagen.update({"C{}".format(i + 1): e.imagen() for i, e in enumerate(self.ejes)})
      imagen.update({"I7": self.pieza == "entrada", "I8": 1225 if lleva and self.en("color") else 2500, "C4": False})
      self.cliente.publish("vio/txt2/in", json.dumps(imagen))
      self.cliente.publish("vio/nfc", json.dumps({"uid": UID if lleva and self.en("nfc") else ""}))
      time.sleep(0.01)

  def parar(self):
    self._fin.set()
    self._hilo.join(1)
    self.cliente.loop_stop()
    self.cliente.disconnect()


@unittest.skipUnless(broker_disponible(), "Mosquitto no responde en {}:{}".format(BROKER, PUERTO))
class TestCicloVGR(unittest.TestCase):

  def test_de_la_entrada_al_almacen_y_al_horno(self):
    almacen = Almacen()
    self.addCleanup(almacen.parar)
    robot = RobotFalso(almacen)
    self.addCleanup(robot.parar)
    proceso = subprocess.Popen(
      [sys.executable, "-W", "ignore", "-u", str(VIRTUAL / "run_virtual.py"), "--estacion", "vgr+hbw", "--broker", BROKER, "--puerto", str(PUERTO)],
      stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8",
      env=dict(os.environ, PYTHONIOENCODING="utf-8", PYTHONDONTWRITEBYTECODE="1"))
    self.addCleanup(proceso.stdout.close)
    self.addCleanup(proceso.wait, 5)
    self.addCleanup(proceso.kill)
    salida = []
    threading.Thread(target=lambda: salida.extend(proceso.stdout), daemon=True).start()

    def esperar(que, condicion, segundos):
      limite = time.monotonic() + segundos
      while not condicion():
        if time.monotonic() > limite or proceso.poll() is not None:
          self.fail("No llega: {}. Recorrido {}\n{}".format(que, robot.recorrido, "".join([x for x in salida if "[display]" not in x][-40:])))
        time.sleep(0.1)

    esperar("guardar", lambda: robot.pieza == "caja" and almacen.eventos[-1:] == [("deja", (750, 70))], 70)
    for color in ("BLUE", "RED"):          # azul no hay: se avisa y se sigue
      robot.cliente.publish(vgr_fingido.TOPIC, json.dumps({"accion": "sacar", "color": color}), qos=1)
    esperar("horno", lambda: robot.pieza == "horno" and len(almacen.eventos) == 8, 60)
    self.assertEqual(robot.recorrido, ["entrada", "ventosa", "caja", "ventosa", "horno"])
    self.assertEqual(almacen.eventos, [("coge", (750, 70)), ("deja", "cinta"), ("coge", "cinta"), ("deja", (750, 70))] * 2)
    self.assertIn("[pedidos] No hay ninguna pieza BLUE en el almacén.\n", salida)


if __name__ == "__main__":
  unittest.main(verbosity=2)
