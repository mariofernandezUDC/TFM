"""Hace que la cámara de la planta siga la pieza. Es un programa aparte: se para con Ctrl+C y la fábrica sigue igual.

No reconoce la pieza en la imagen. Los sensores ya dicen en qué estación está, y con eso se manda la cámara a una
posición guardada (POSICIONES). Usa las mismas órdenes que los botones del panel (`o/ptu`), sin tocar el programa original.

Uso (PowerShell, en Github/TFM):
  py -3.12 virtual/validacion/seguir_pieza.py                 sigue la pieza (broker de la planta, 1884)
  py -3.12 virtual/validacion/seguir_pieza.py --ir robot      solo apunta la cámara a un sitio y termina
  py -3.12 virtual/validacion/seguir_pieza.py --donde         dice a dónde apunta ahora, para rellenar POSICIONES
Con --virtual, lo mismo en la fábrica virtual (1883).

⚠️ No usarlo en las tandas de validar. Los motores de la cámara, del robot y del almacén comparten código y variables en
el programa original (Axes1Ref.py), así que moverla podría cambiar cómo trabaja la planta. Además, si un
eje se atasca, ese código cierra el programa entero.
"""

import argparse
import json
import sys
import threading
import time
from pathlib import Path

AQUI = Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI))

from buscar_fallos import Vigia   # noqa: E402

# 🔧 Provisional, sacado de la planta virtual: (giro, inclinación) en pasos. En la maqueta: apuntar la cámara con los
# botones del panel, ejecutar --donde y escribir aquí los dos números.
POSICIONES = {
  "robot": (1125, 325),           # entrada, sensor de color, chip, salida y el camino del almacén al horno
  "mesa": (300, 140),             # brazo del horno, mesa giratoria y fresa
  "clasificadora": (425, 260),
  "rampas": (700, 280),
}
LIMITES = (1500, 650)             # el programa admite 1550 y 700; se deja margen
# A dónde mirar cuando pasa cada cosa. Lo que no está aquí no mueve la cámara.
MIRAR = {
  "pieza en la entrada": "robot", "caja en la cinta": "robot", "entra al horno": "mesa", "a la cinta": "clasificadora",
  "llega a los cilindros": "rampas", "en su rampa": "rampas", "la coge de la rampa": "robot",
}
CERCA = 10                        # la orden más pequeña es 1 «grado» del panel, que son 10 pasos
QUIETA_S = 0.6                    # sin cambios de posición en este tiempo, está parada
SIN_MOVERSE_S = 3                 # si tras una orden no se mueve en este tiempo, se deja de intentar


class Camara:
  """Lleva la cámara a una posición con órdenes relativas, un eje cada vez y nunca con ella en marcha."""

  def __init__(self, mandar):
    self.mandar = mandar          # función (cmd, grados)
    self.pos, self.cambio, self.destino, self.orden, self.fallidas = None, 0.0, None, None, 0

  def posicion(self, t, p):
    if p.get("pan") is None or p.get("tilt") is None:
      return                      # todavía busca su referencia
    nueva = (p["pan"], p["tilt"])
    if nueva != self.pos:
      self.pos, self.cambio, self.fallidas = nueva, t, 0

  def ir(self, destino):
    self.destino = tuple(min(max(d, 0), m) for d, m in zip(destino, LIMITES))
    self.fallidas = 0

  def paso(self, t):
    """Llamar a menudo. Devuelve True cuando ha llegado o no hay a dónde ir."""
    if self.destino is None:
      return True
    if self.pos is None or t - self.cambio < QUIETA_S:
      return False
    if self.orden is not None:
      if self.cambio < self.orden and t - self.orden < SIN_MOVERSE_S:
        return False              # aún no ha empezado a moverse
      if self.cambio < self.orden:
        self.fallidas += 1
      self.orden = None
    if self.fallidas >= 2:
      print("  !! La cámara no se mueve. No insisto hasta la próxima estación.")
      self.destino = None
      return True
    for eje, (mas, menos) in enumerate((("relmove_right", "relmove_left"), ("relmove_up", "relmove_down"))):
      grados = round((self.destino[eje] - self.pos[eje]) / 10)
      if abs(self.destino[eje] - self.pos[eje]) > CERCA and grados:
        self.mandar(mas if grados > 0 else menos, abs(grados))
        self.orden = t
        return False
    self.destino = None
    return True


class Seguidor:
  """De los mensajes de la planta a la estación a la que hay que mirar."""

  def __init__(self):
    self.vigia, self.sitio = Vigia(), None

  def mensaje(self, t, topic, p, retenido):
    """El nombre del sitio nuevo, o None si no hay que moverse."""
    self.vigia.mensaje(t, topic, p, retenido)
    ciclo = self.vigia.ciclo
    vistos = [(tn, n) for n, tn in ciclo["t"].items() if n in MIRAR] if ciclo else []
    if not vistos:
      return None
    sitio = MIRAR[max(vistos, key=lambda x: x[0])[1]]
    if sitio == self.sitio:
      return None
    self.sitio = sitio
    return sitio


def main(argv=None):
  p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
  p.add_argument("--ir", choices=sorted(POSICIONES), help="solo apunta la cámara ahí y termina")
  p.add_argument("--donde", action="store_true", help="solo dice a dónde apunta")
  p.add_argument("--virtual", action="store_true")
  p.add_argument("--broker", default="localhost")
  p.add_argument("--puerto", type=int, help="por defecto 1884; con --virtual, 1883")
  a = p.parse_args(argv)
  if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")
  puerto = a.puerto or (1883 if a.virtual else 1884)
  topic_orden = "vio/ssc/orden" if a.virtual else "o/ptu"
  import paho.mqtt.client as mqtt
  from paho.mqtt.enums import CallbackAPIVersion

  cliente = mqtt.Client(callback_api_version=CallbackAPIVersion.VERSION2, client_id="seguir-pieza-{}".format(int(time.time())))
  cerrojo, seguidor = threading.Lock(), Seguidor()
  camara = Camara(lambda cmd, grados: cliente.publish(topic_orden, json.dumps({"cmd": cmd, "degree": grados}), qos=1))

  def al_llegar(_c, _u, m):
    try:
      datos = json.loads(m.payload)
      with cerrojo:
        if m.topic == "dt/ssc/camera":
          camara.posicion(time.time(), datos)
        elif not (a.ir or a.donde):
          sitio = seguidor.mensaje(time.time(), m.topic, datos, m.retain)
          if sitio:
            print("{}  la cámara mira a: {}".format(time.strftime("%H:%M:%S"), sitio))
            camara.ir(POSICIONES[sitio])
    except Exception as e:        # un mensaje raro no puede dejar la cámara sin control
      print("  !! Mensaje no entendido en {} ({!r})".format(m.topic, e))

  cliente.on_connect = lambda c, _u, _f, codigo, _p: c.subscribe("dt/#", qos=1)
  cliente.on_message = al_llegar
  try:
    cliente.connect(a.broker, puerto, keepalive=30)
  except OSError as e:
    print("No se puede conectar con {}:{} ({}). ¿Está arrancado ese broker?".format(a.broker, puerto, e))
    return 1
  cliente.loop_start()
  try:
    time.sleep(1)
    if camara.pos is None and a.virtual:
      camara.mandar("relmove_up", 1)   # la virtual solo dice dónde está al moverse; la planta deja el último dato en el broker
    limite = time.time() + 5
    while camara.pos is None and time.time() < limite:
      time.sleep(0.1)
    if camara.pos is None:
      print("La planta no dice dónde está la cámara (dt/ssc/camera). ¿Está el programa en marcha?")
      return 1
    if a.donde:
      print("giro {:.0f}, inclinación {:.0f}".format(*camara.pos))
      return 0
    if a.ir:
      camara.ir(POSICIONES[a.ir])
      limite = time.time() + 40
      while time.time() < limite:
        with cerrojo:
          if camara.paso(time.time()):
            break
        time.sleep(0.1)
      print("La cámara está en giro {:.0f}, inclinación {:.0f}".format(*camara.pos))
      return 0 if all(abs(d - x) <= CERCA for d, x in zip(POSICIONES[a.ir], camara.pos)) else 1
    print("Siguiendo la pieza. Ctrl+C para dejar la cámara quieta; la fábrica sigue igual.")
    while True:
      with cerrojo:
        camara.paso(time.time())
      time.sleep(0.1)
  except KeyboardInterrupt:
    return 0
  finally:
    cliente.disconnect()
    cliente.loop_stop()


if __name__ == "__main__":
  sys.exit(main())
