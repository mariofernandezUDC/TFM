"""Graba TODA la fábrica en un archivo, para el día de la maqueta. Solo escucha: no manda nada.

Es grabar_trazas.py, pero con todas las estaciones a la vez y con tres ayudas:
  - Cada 5 s dice de qué estaciones están llegando datos y avisa si hace rato que no llega nada.
  - Notas: escribe algo y pulsa Intro («entra blanca 1»). Queda guardado con su hora.
  - Al parar (Ctrl+C) hace un resumen y dice qué ha faltado, para poder repetirlo allí mismo.

El archivo tiene el mismo formato que los de grabar_trazas.py. Las fotos de la cámara (i/cam) no se
guardan, solo su tamaño: pesan mucho y puede salir gente.

Uso (PowerShell, en Github/TFM):
  py -3.12 virtual/validacion/grabar_fabrica.py --nombre entradas
  py -3.12 virtual/validacion/grabar_fabrica.py --virtual --nombre pedidos      la fábrica virtual, para compararlas
  py -3.12 virtual/validacion/grabar_fabrica.py --revisar virtual/validacion/trazas/fabrica_entradas_….jsonl

Por defecto escucha en localhost:1884, el broker de la planta real (D011). Con --virtual, en el 1883.
De la virtual no se guarda `vio/*`, que son 600 mensajes por segundo: se compara con `dt/*`, igual que la real.
"""

import argparse
import json
import os
import re
import sys
import threading
import time
from datetime import datetime
from pathlib import Path

AQUI = Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI))

from a_eventos import leer_traza          # noqa: E402
from grabar_trazas import linea_mensaje   # noqa: E402

NOTA = "nota"                # topic de las notas: no pasa por MQTT
SIN_DATOS_S = 15

# Lo que publica cada estación al moverse (vscode/lib/Digital_Twin.py). La cámara solo, si se la mueve.
ESTACIONES = {
  "Robot (VGR)": ["dt/vgr/pos", "dt/vgr/grip"],
  "Entrada y salida (DPS)": ["dt/dps/dsi", "dt/dps/color", "dt/dps/nfc", "dt/dps/dso"],
  "Almacén (HBW)": ["dt/hbw/pos", "dt/hbw/belt"],
  "Horno (MPO)": ["dt/mpo/oven", "dt/mpo/arm", "dt/mpo/turntable", "dt/mpo/belt"],
  "Clasificadora (SLD)": ["dt/sld/belt", "dt/sld/cylinder"],
  "Semáforo (SSC)": ["dt/ssc/leds"],
  "Cámara (SSC)": ["dt/ssc/camera"],
}


def linea(t_pc, topic, retain, carga):
  if topic.endswith("i/cam"):
    carga = json.dumps({"foto_bytes": len(carga)}).encode()
  return linea_mensaje(t_pc, topic, retain, carga)


class Cuenta:
  """Cuántos mensajes han llegado de cada topic. Los retenidos no cuentan: son de antes de grabar."""

  def __init__(self, prefijo=""):
    self.prefijo, self.topics, self.notas, self.primero, self.ultimo = prefijo, {}, [], None, None

  def apuntar(self, t, topic, retain, payload=None):
    topic = topic.removeprefix(self.prefijo)
    if topic == NOTA:
      self.notas.append((t, payload))
    elif not retain:
      self.primero = self.primero or t
      self.ultimo = t
      self.topics[topic] = self.topics.get(topic, 0) + 1

  def de(self, estacion):
    return sum(self.topics.get(t, 0) for t in ESTACIONES[estacion])

  def linea(self):
    return "  ".join("{} {}".format(re.search(r"\((\w+)\)", e).group(1) if "Cámara" not in e else "cámara", self.de(e))
                     for e in ESTACIONES)

  def resumen(self):
    if not self.topics:
      return "No ha llegado NADA. Mira que FactoryMain esté en marcha y que el TXT salga en la ventana del broker."
    r = ["{} mensajes en {:.0f} s y {} notas.".format(sum(self.topics.values()), self.ultimo - self.primero, len(self.notas)), ""]
    for e, topics in ESTACIONES.items():
      faltan = [t for t in topics if t not in self.topics]
      r.append("  {} {:<24}{:>6} mensajes{}".format(
        "OK   " if not faltan else "FALTA", e, self.de(e), "   sin datos de " + ", ".join(faltan) if faltan else ""))
    r += ["", "Que falte algo no siempre es un fallo: solo se publica lo que cambia. Al meter piezas no se mueven",
          "ni el horno ni la clasificadora, y la cámara solo si la mueves tú."]
    if self.notas:
      r += ["", "Notas:"] + ["  {}  {}".format(datetime.fromtimestamp(t).strftime("%H:%M:%S"), n) for t, n in self.notas]
    return "\n".join(r)


def revisar(ruta):
  _, mensajes = leer_traza(ruta)
  c = Cuenta()
  for m in mensajes:
    c.apuntar(m["t_pc"], m["topic"], m["retain"], m["payload"])
  return c


def main(argv=None):
  p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
  p.add_argument("--nombre", default="dia", help="para reconocer el archivo: entradas, pedidos, camara…")
  p.add_argument("--revisar", metavar="ARCHIVO", help="no graba: hace el resumen de una grabación")
  p.add_argument("--broker", default="localhost")
  p.add_argument("--virtual", action="store_true", help="graba la fábrica virtual (run_virtual.py --estacion fabrica)")
  p.add_argument("--puerto", type=int, help="por defecto 1884; con --virtual, 1883")
  p.add_argument("--segundos", type=float, default=0, help="0 = hasta Ctrl+C")
  p.add_argument("--prefijo", default="", help="solo para ensayos: escucha <prefijo># y lo quita")
  p.add_argument("--carpeta", default=str(AQUI / "trazas"))
  a = p.parse_args(argv)
  for flujo in (sys.stdout, sys.stdin):
    if hasattr(flujo, "reconfigure"):
      flujo.reconfigure(encoding="utf-8")

  if a.revisar:
    print(revisar(a.revisar).resumen())
    return 0

  a.puerto = a.puerto or (1883 if a.virtual else 1884)
  origen = "virtual" if a.virtual else "real"
  import paho.mqtt.client as mqtt
  from paho.mqtt.enums import CallbackAPIVersion

  nombre = re.sub(r"[^\w-]+", "_", a.nombre)
  salida = Path(a.carpeta) / "fabrica_{}{}_{}.jsonl".format("virtual_" if a.virtual else "", nombre, datetime.now().strftime("%Y%m%d_%H%M%S"))
  salida.parent.mkdir(parents=True, exist_ok=True)
  cuenta, cerrojo = Cuenta(), threading.Lock()

  cliente = mqtt.Client(callback_api_version=CallbackAPIVersion.VERSION2, client_id="grabador-fabrica-{}".format(int(time.time())))

  def al_conectar(c, _u, _f, codigo, _p):
    if codigo.is_failure:
      print("El broker rechaza la conexión: {}".format(codigo))
      return
    c.subscribe(a.prefijo + "#", qos=1)
    print("Conectado a {}:{}. Grabando en {}".format(a.broker, a.puerto, salida))
    print("Escribe una nota y pulsa Intro cuando pase algo («entra blanca 1»). Ctrl+C para terminar.")

  def guardar(t, topic, retain, carga):
    if topic.startswith("vio/"):
      return
    with cerrojo:
      if archivo.closed:
        return
      texto = linea(t, topic, retain, carga)
      archivo.write(texto + "\n")
      archivo.flush()             # si se apaga el PC, lo grabado hasta ahí está a salvo
      cuenta.apuntar(t, topic, retain, json.loads(texto)["payload"])

  def leer_notas():
    for texto in sys.stdin:
      if texto.strip():
        guardar(time.time(), NOTA, False, json.dumps(texto.strip()).encode())
        print("  nota guardada")

  cliente.on_connect = al_conectar
  cliente.on_disconnect = lambda _c, _u, _f, codigo, _p: codigo.is_failure and print("!! Se ha cortado la conexión con el broker. Reintentando…")
  cliente.on_message = lambda _c, _u, m: guardar(time.time(), m.topic.removeprefix(a.prefijo), m.retain, m.payload)
  archivo = open(salida, "x", encoding="utf-8")
  archivo.write(json.dumps({"cabecera": {"origen": origen, "color": "mezcla", "nombre": a.nombre, "broker": a.broker, "puerto": a.puerto,
                                         "topics": [a.prefijo + "#"], "inicio": datetime.now().isoformat(timespec="milliseconds")}},
                           ensure_ascii=False) + "\n")
  try:
    cliente.connect(a.broker, a.puerto, keepalive=30)
  except OSError as e:
    print("No se puede conectar con {}:{} ({}). ¿Está arrancado ese broker?".format(a.broker, a.puerto, e))
    archivo.close()
    salida.unlink()               # recién creado y solo con la cabecera
    return 1
  cliente.loop_start()
  threading.Thread(target=leer_notas, daemon=True).start()

  inicio = time.time()
  try:
    while a.segundos <= 0 or time.time() - inicio < a.segundos:
      time.sleep(min(5, a.segundos or 5))
      callado = time.time() - (cuenta.ultimo or inicio)
      print("  {}{}".format(cuenta.linea(), "   !! {:.0f} s sin recibir nada".format(callado) if callado > SIN_DATOS_S else ""))
  except KeyboardInterrupt:
    pass
  finally:
    cliente.disconnect()
    cliente.loop_stop()
    with cerrojo:
      archivo.close()
  print("\n" + cuenta.resumen() + "\n\nGuardado en {}".format(salida))
  return 0


if __name__ == "__main__":
  codigo = main()
  sys.stdout.flush()
  os._exit(codigo)   # el hilo de las notas sigue esperando el teclado y sys.exit() se quejaría
