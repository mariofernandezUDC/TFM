"""Graba TODA la fábrica en un archivo, para el día de la maqueta. Solo escucha: no manda nada (salvo con --fotos).

Es grabar_trazas.py, pero con todas las estaciones a la vez y con tres ayudas:
  - Cada 5 s dice de qué estaciones están llegando datos y avisa si hace rato que no llega nada.
  - Notas: escribe algo y pulsa Intro («entra blanca 1»). Queda guardado con su hora.
  - Al parar (Ctrl+C) hace un resumen y dice qué ha faltado, para poder repetirlo allí mismo.

El archivo tiene el mismo formato que los de grabar_trazas.py.

Mientras graba, vigila las piezas: si una no llega a tiempo al siguiente sensor, avisa al momento y deja un
resumen en la carpeta <grabación>_fallos (buscar_fallos.py). Con imágenes, añade las fotos de ese rato:
  --movil URL   un móvil con una aplicación que dé la foto actual en una dirección web. No toca la planta.
  --fotos       la cámara de la planta. Es lo ÚNICO que manda algo a la planta: `c/cam`, lo mismo que el
                interruptor de la cámara del panel. No la mueve, y al terminar la apaga. No usarlo en las tandas
                de validar: no se ha medido si la cámara carga el TXT.
Si las imágenes fallan, los datos se siguen grabando. Las fotos no van a git, porque puede salir gente.
Sin --fotos, de cada imagen de la planta (i/cam) solo se apunta el tamaño.

Uso (PowerShell, en Github/TFM):
  py -3.12 virtual/validacion/grabar_fabrica.py --nombre entradas
  py -3.12 virtual/validacion/grabar_fabrica.py --virtual --nombre pedidos      la fábrica virtual, para compararlas
  py -3.12 virtual/validacion/grabar_fabrica.py --revisar virtual/validacion/trazas/fabrica_entradas_….jsonl

Por defecto escucha en localhost:1884, el broker de la planta real (D011). Con --virtual, en el 1883.
De la virtual no se guarda `vio/*`, que son 600 mensajes por segundo: se compara con `dt/*`, igual que la real.
"""

import argparse
import base64
import binascii
import json
import os
import re
import sys
import threading
import time
import urllib.request
from datetime import datetime
from pathlib import Path

AQUI = Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI))

from a_eventos import leer_traza          # noqa: E402
from buscar_fallos import Vigia, guardar_fallo, nombre_foto, texto as texto_fallo   # noqa: E402
from grabar_trazas import linea_mensaje   # noqa: E402

NOTA = "nota"                # topic de las notas: no pasa por MQTT
SIN_DATOS_S = 15
FOTOS_POR_S = 2
SIN_FOTOS_S = 10             # si no llega ninguna en este tiempo, se vuelve a pedir y se avisa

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


def guardar_foto(t_pc, carga, carpeta):
  """Guarda la imagen de un mensaje i/cam. Devuelve lo que queda apuntado en la grabación, o None si no se entiende."""
  try:
    p = json.loads(carga)
    imagen = base64.b64decode(p["data"].partition("base64,")[2], validate=True)
    ts = p["ts"]                  # la hora del programa, la misma que llevan los datos
  except (ValueError, KeyError, TypeError, AttributeError, binascii.Error):
    return None
  if not imagen:
    return None
  nombre = nombre_foto("planta", t_pc)
  try:
    carpeta.mkdir(exist_ok=True)
    (carpeta / nombre).write_bytes(imagen)
  except OSError:
    return None
  return {"ts": ts, "foto": nombre}


class Movil(threading.Thread):
  """Pide fotos al móvil mientras se graba. Si no contesta, avisa una vez y lo sigue intentando."""

  def __init__(self, url, carpeta):
    super().__init__(daemon=True)
    self.url, self.carpeta, self.fotos, self.bien, self.fin = url, carpeta, 0, None, threading.Event()
    self.red = urllib.request.build_opener(urllib.request.ProxyHandler({}))   # está en la misma red: sin proxy

  def una(self):
    with self.red.open(self.url, timeout=3) as r:
      imagen = r.read(10_000_000)
    if not imagen.startswith(b"\xff\xd8"):
      raise ValueError("la dirección contesta, pero no da una foto JPEG")
    self.carpeta.mkdir(exist_ok=True)
    (self.carpeta / nombre_foto("movil", time.time())).write_bytes(imagen)
    self.fotos += 1

  def run(self):
    while not self.fin.is_set():
      empieza = time.time()
      try:
        self.una()
        bien = True
      except Exception as e:      # pase lo que pase con el móvil, no puede parar la grabación
        bien = False
        if self.bien is not False:
          print("  !! El móvil no da fotos ({}). Lo sigo intentando; los datos se siguen grabando.".format(e))
      if bien and not self.bien:
        print("  Móvil conectado: llegan fotos.")
      self.bien = bien
      self.fin.wait(max(0.05, 1 / FOTOS_POR_S - (time.time() - empieza)) if bien else 3)


def linea(t_pc, topic, retain, carga, fotos=None):
  if topic.endswith("i/cam"):
    apunte = guardar_foto(t_pc, carga, fotos) if fotos else None
    carga = json.dumps(apunte or {"foto_bytes": len(carga)}).encode()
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
  p.add_argument("--fotos", action="store_true", help="enciende la cámara de la planta y guarda sus imágenes")
  p.add_argument("--movil", metavar="URL", help="dirección de la foto del móvil, p. ej. http://192.168.1.40:8080/shot.jpg")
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
  fotos = salida.with_name(salida.stem + "_fotos")
  vigia, avisos = Vigia(), []
  movil = Movil(a.movil, fotos) if a.movil else None
  visto = {"fotos": 0, "ultima": 0.0}

  cliente = mqtt.Client(callback_api_version=CallbackAPIVersion.VERSION2, client_id="grabador-fabrica-{}".format(int(time.time())))

  def al_conectar(c, _u, _f, codigo, _p):
    if codigo.is_failure:
      print("El broker rechaza la conexión: {}".format(codigo))
      return
    c.subscribe(a.prefijo + "#", qos=1)
    print("Conectado a {}:{}. Grabando en {}".format(a.broker, a.puerto, salida))
    if a.fotos:
      camara(True)
    print("Escribe una nota y pulsa Intro cuando pase algo («entra blanca 1»). Ctrl+C para terminar.")

  def camara(encendida):
    return cliente.publish(a.prefijo + "c/cam", json.dumps({"on": encendida, "fps": FOTOS_POR_S}), qos=1)

  def guardar(t, topic, retain, carga):
    if topic.startswith("vio/"):
      return
    with cerrojo:
      if archivo.closed:
        return
      texto = linea(t, topic, retain, carga, fotos if a.fotos else None)
      if topic == "i/cam" and '"foto":' in texto:
        visto.update(fotos=visto["fotos"] + 1, ultima=t)
      archivo.write(texto + "\n")
      archivo.flush()             # si se apaga el PC, lo grabado hasta ahí está a salvo
      payload = json.loads(texto)["payload"]
      cuenta.apuntar(t, topic, retain, payload)
      vigilar(lambda: vigia.mensaje(t, topic, payload, retain))

  def vigilar(que):
    """Un error al vigilar no puede parar la grabación."""
    try:
      for f in que():
        avisos.append(f)
        threading.Thread(target=avisar, args=(f,), daemon=True).start()
    except Exception as e:
      print("  !! Error al vigilar ({!r}). Los datos se siguen grabando.".format(e))

  def avisar(f):
    print("\n\a!! {}".format(texto_fallo(f)))
    try:
      print("  Guardado en {}\n".format(guardar_fallo(f, salida)))
    except Exception as e:
      print("  No he podido guardar el aviso ({!r}).\n".format(e))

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

  if movil:
    movil.start()

  inicio = proxima = time.time()
  try:
    while a.segundos <= 0 or time.time() - inicio < a.segundos:
      time.sleep(0.5)
      with cerrojo:
        vigilar(lambda: vigia.mirar(time.time()))
      if time.time() - proxima < 5:
        continue
      proxima = time.time()
      callado = time.time() - (cuenta.ultimo or inicio)
      print("  {}{}{}".format(cuenta.linea(), ("  fotos {}".format(visto["fotos"]) if a.fotos else "") + ("  móvil {}".format(movil.fotos) if movil else ""),
                              "   !! {:.0f} s sin recibir nada".format(callado) if callado > SIN_DATOS_S else ""))
      if a.fotos and time.time() - max(visto["ultima"], inicio) > SIN_FOTOS_S:
        print("  !! No llegan fotos de la cámara. La vuelvo a encender; los datos se siguen grabando.")
        camara(True)
  except KeyboardInterrupt:
    pass
  finally:
    if movil:
      movil.fin.set()
    if a.fotos and cliente.is_connected():
      try:
        camara(False).wait_for_publish(2)
      except (RuntimeError, ValueError):
        print("!! No he podido apagar la cámara. Apágala desde el panel.")
    cliente.disconnect()
    cliente.loop_stop()
    with cerrojo:
      archivo.close()
  print("\n" + cuenta.resumen() + "\n\nGuardado en {}".format(salida))
  print("Fallos vistos: {}".format(len(avisos)) + "".join("\n  {}  pieza {}: falta «{}» ({})".format(
    datetime.fromtimestamp(f["t"]).strftime("%H:%M:%S"), f["pieza"], f["falta"], f["estacion"]) for f in avisos))
  if movil:
    print("{} fotos del móvil en {}".format(movil.fotos, fotos) if movil.fotos else "Ninguna foto del móvil.")
  if a.fotos:
    print("{} fotos en {}".format(visto["fotos"], fotos) if visto["fotos"] else "Ninguna foto de la cámara de la planta.")
  return 0


if __name__ == "__main__":
  codigo = main()
  sys.stdout.flush()
  os._exit(codigo)   # el hilo de las notas sigue esperando el teclado y sys.exit() se quejaría
