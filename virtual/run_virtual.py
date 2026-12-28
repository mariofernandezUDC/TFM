"""Lanzador de la planta virtual: ejecuta un programa de control sobre la librería virtual.

- Sin `--programa`: lanza el código original de la fábrica, sin cambiarlo. Qué estación:
    --estacion sld      `thread_SLD` de vscode/lib/SLD.py (hito 1, por defecto)
    --estacion mpo      `thread_MPO` de vscode/lib/MPO.py (M3; TXT 3 y 4)
    --estacion mpo+sld  las dos a la vez: la pieza pasa del MPO a la SLD (TXT 3, 4 y 5)
    --estacion hbw      `thread_HBW` de vscode/lib/HBW.py (TXT 1), con un VGR fingido que le hace los pedidos
    --estacion vgr+hbw  `thread_VGR` y `thread_DPS` originales con el almacén (TXT 1 y 2)
    --estacion ssc      la cámara y el semáforo: `init_SSC_PTU` y `thread_lights` originales (TXT 0)
    --estacion fabrica  las seis estaciones a la vez (TXT 0 a 5)
- Con `--programa ruta.py`: ejecuta el programa de un alumno, de arriba abajo,
  igual que el TXT ejecuta un `main.py` de ROBO Pro Coding (`__name__ == "__main__"`).

En los dos casos este script:
1. Pone virtual/ por delante en sys.path, para que `import fischertechnik`
   cargue la librería virtual, y añade vscode/ para encontrar `lib`.
2. Define los niveles de log propios que usa la SLD, con los mismos números
   que vscode/lib/Log.py, sin importar lib.Log (arrastraría media fábrica).
3. Pide un reloj de 1 ms y configura el broker.

Si el programa del alumno lanza una excepción (en el hilo principal o en uno
suyo), el lanzador para todas las salidas en el acto (motor parado y válvulas
cerradas), enseña el error y termina con código 1. Sin latido, Unity pasa a
estado seguro (D006.5). Si el programa acaba o se para con Ctrl+C, también se
paran las salidas: la cinta nunca se queda en marcha.

Uso:  py -3.12 virtual/run_virtual.py [--estacion sld|mpo|mpo+sld|hbw|vgr+hbw|ssc|fabrica] [--programa ruta.py] [--broker localhost] [--puerto 1883] [--log INFO]
"""

import argparse
import logging
import os
import runpy
import sys
import threading
import time
import traceback
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
VIRTUAL = RAIZ / "virtual"
VSCODE = RAIZ / "vscode"

# Niveles de vscode/lib/Log.py:
#   initlog() -> TRACE0 = 1, TRACE = 9
#   initlog_GUI(5, 0, 0) -> TRACE0_GUI = 5, TRACE_GUI = 0, DEBUG_GUI = 0
#   initlog_FCL(4, 0, 0) -> TRACE0_FCL = 4, TRACE_FCL = 0, DEBUG_FCL = 0
# La SLD usa DEBUG, TRACE, TRACE0, TRACE0_GUI (SLD_Display), TRACE_FCL y DEBUG_FCL (SLD_MQTT).
NIVELES_LOG = {
  "TRACE0": 1,
  "TRACE": 9,
  "TRACE0_GUI": 5,
  "TRACE_GUI": 0,
  "DEBUG_GUI": 0,
  "TRACE0_FCL": 4,
  "TRACE_FCL": 0,
  "DEBUG_FCL": 0,
  # initlog_A2R(2, 0, 0): ejes con finales de carrera (Axes2Ref.py), los usa el MPO
  "TRACE0_A2R": 2,
  "TRACE_A2R": 0,
  "DEBUG_A2R": 0,
  # initlog_A1R(1, 0, 0) y initlog_HBW(7, 17, 27): ejes con encoder (Axes1Ref.py) y almacén (HBW_AxesNRef.py).
  # Al nivel 1 no se le cambia el nombre: ya se llama TRACE0.
  "TRACE0_A1R": 1,
  "TRACE_A1R": 0,
  "DEBUG_A1R": 0,
  # initlog_FSM(3, 0, 23) y initlog_VGR(6, 16, 26): las peticiones entre el VGR y el almacén (Factory.py, HBW.py).
  "TRACE0_FSM": 3,
  "TRACE_FSM": 0,
  "DEBUG_FSM": 23,
  "TRACE0_VGR": 6,
  "TRACE_VGR": 16,
  "DEBUG_VGR": 26,
  "TRACE0_HBW": 7,
  "TRACE_HBW": 17,
  "DEBUG_HBW": 27,
  # initlog_NFC(8, 0, 0): el lector de chips del VGR (Nfc.py).
  "TRACE0_NFC": 8,
  "TRACE_NFC": 0,
  "DEBUG_NFC": 0,
}

# Qué TXT se conectan por vio en cada caso. El resto son tontos (D006.9).
ESTACIONES = {"sld": {5}, "mpo": {3, 4}, "mpo+sld": {3, 4, 5}, "hbw": {1},
              "vgr+hbw": {1, 2}, "ssc": {0}, "fabrica": {0, 1, 2, 3, 4, 5}}

# Órdenes de mover la cámara, con el formato de la maqueta: {"cmd": "relmove_left", "degree": 10}
TOPIC_CAMARA = "vio/ssc/orden"

# Mismo formato que Log.py
FORMATO_LOG = "%(asctime)s [%(threadName)s] %(levelname)-10s %(funcName)3s %(message)s   #%(filename)3s:%(lineno)d"

RAYA = "=" * 70


def definir_niveles_log():
  for nombre, numero in NIVELES_LOG.items():
    setattr(logging, nombre, numero)
    # Al nivel 0 no se le pone nombre: pisaría el de NOTSET. Un mensaje de nivel 0
    # nunca se muestra, igual que en el TXT con esta configuración.
    if numero > 0 and nombre != "TRACE0_A1R":
      logging.addLevelName(numero, nombre)


def reloj_de_1_ms():
  """En Windows pide un reloj del sistema de 1 ms para este proceso.

  Por defecto Windows despierta los sleep cada ~15,6 ms. Con 1 ms, el
  time.sleep(0.001) de SLD.py dura lo mismo que en el TXT (Linux) y el hilo
  de vio vigila la imagen cada 10 ms de verdad.
  """
  if os.name == "nt":
    import atexit
    import ctypes
    ctypes.windll.winmm.timeBeginPeriod(1)
    atexit.register(ctypes.windll.winmm.timeEndPeriod, 1)

    # Windows 11 puede dejar de respetar ese reloj si la ventana del proceso no se ve. Se le pide que no:
    # ProcessPowerThrottling (4), control = IGNORE_TIMER_RESOLUTION (4), estado = 0. Si falla, no pasa
    # nada grave: vio._ceder() evita que se amontonen las imágenes también en ese caso.
    class _Ahorro(ctypes.Structure):
      _fields_ = [("version", ctypes.c_ulong), ("control", ctypes.c_ulong), ("estado", ctypes.c_ulong)]
    k32 = ctypes.WinDLL("kernel32")
    k32.GetCurrentProcess.restype = ctypes.c_void_p
    k32.SetProcessInformation.argtypes = [ctypes.c_void_p, ctypes.c_int, ctypes.c_void_p, ctypes.c_ulong]
    ahorro = _Ahorro(1, 4, 0)
    k32.SetProcessInformation(k32.GetCurrentProcess(), 4, ctypes.byref(ahorro), ctypes.sizeof(ahorro))


def preparar(args):
  # Una línea por print, aunque la salida vaya a un archivo o a otro proceso.
  sys.stdout.reconfigure(line_buffering=True)
  reloj_de_1_ms()
  # Durante el sondeo continuo de I3 y C1, paho necesita recibir las imágenes en otro hilo.
  sys.setswitchinterval(0.001)

  # Sin esto, Python guardaría los .pyc de SLD.py en vscode/lib/__pycache__/,
  # y en vscode/ no se escribe nada.
  sys.dont_write_bytecode = True
  sys.path.insert(0, str(VSCODE))
  sys.path.insert(0, str(VIRTUAL))

  definir_niveles_log()
  nivel = NIVELES_LOG.get(args.log) or getattr(logging, args.log)
  logging.basicConfig(level=nivel, format=FORMATO_LOG, stream=sys.stdout)

  from fischertechnik import vio
  vio.configurar(args.broker, args.puerto)


# --- Sin --programa: el código original de la fábrica ---

def aplicar_calibracion_de_fabrica(sld, timeout=5.0):
  """Hace lo mismo que FactoryMain.py:102 en el TXT: cargar la calibración después de arrancar thread_SLD.

  En el TXT, loadFileFactoryCalib() acaba en set_calib_data_SLD() (File.py:69), que fija
  el umbral rojo/azul en 1460 (SLD.py:155-170). Sin esta llamada la virtual se queda con
  el 1400 que pone thread_SLD al empezar (SLD.py:52-55) y no ejecuta el mismo código que
  la maqueta (D011.5, D012).

  Se espera a que thread_SLD haya puesto sus umbrales por defecto: si se llamara antes,
  el hilo pisaría el 1460 con su 1400.
  """
  limite = time.monotonic() + timeout
  while sld.thresh_red_blue is None:
    if time.monotonic() > limite:
      raise RuntimeError("thread_SLD no ha puesto sus umbrales en {} s".format(timeout))
    time.sleep(0.01)
  # set_calib_data_SLD ignora su argumento (SLD.py:167-168): el 1460 está escrito dentro.
  sld.set_calib_data_SLD(None)


def preparar_ejes():
  """Lo que FactoryMain.py hace antes de lanzar thread_MPO y thread_HBW, y un arreglo para Windows.

  initlib_Axes2Ref() pone la velocidad y los timeouts de los ejes (FactoryMain.py:79). Si un eje
  no llega a su final de carrera a tiempo, Axes2Ref.py cierra el programa con os._exit(os.EX_OK),
  y EX_OK solo existe en Linux (el TXT): sin definirlo, en Windows fallaría el hilo y el motor
  se quedaría en marcha.
  """
  if not hasattr(os, "EX_OK"):
    os.EX_OK = 0
  from lib.Axes2Ref import initlib_Axes2Ref
  initlib_Axes2Ref()


def preparar_almacen(args):
  """Lo que necesita thread_HBW además de sus E/S. HBW.py y HBW_Storage.py no se tocan.

  - initlib_Axes1Ref(): límites y timeouts de los ejes con encoder (FactoryMain.py:78).
  - El inventario se guarda en /opt/ft/workspaces, que solo existe en el TXT. Aquí va a una carpeta
    temporal nueva: el almacén virtual empieza siempre vacío, igual que las cajas de Unity al darle a Play.
  """
  import builtins
  import tempfile
  from types import SimpleNamespace
  from lib.Axes1Ref import initlib_Axes1Ref
  from lib import HBW_Storage

  initlib_Axes1Ref()
  carpeta = Path(tempfile.mkdtemp(prefix="hbw_virtual_"))
  aqui = lambda ruta: carpeta / Path(ruta).name
  HBW_Storage.open = lambda ruta, *a, **k: builtins.open(aqui(ruta), *a, **k)
  HBW_Storage.exists = lambda ruta: aqui(ruta).exists()
  HBW_Storage.subprocess = SimpleNamespace(Popen=lambda *a, **k: None)   # el chmod 777 de Linux


def sin_camara():
  """`cv2` y `lib.camera` (las imágenes de la cámara) no están en el PC: módulos vacíos."""
  import types
  for nombre in ("cv2", "lib.camera"):
    sys.modules.setdefault(nombre, types.ModuleType(nombre))


def preparar_vgr(args):
  """Lo que necesita thread_VGR además de sus E/S, en el orden de FactoryMain.py. VGR.py y DPS.py no se tocan.

  - VGR.py importa media fábrica, y con ella la cámara: sin_camara().
  - El lector NFC: nfc_virtual.py (FactoryMain.py:80).
  - thread_DPS pone los umbrales de color, arranca dos hilos y se queda en `while True: pass`. En el PC
    esa vuelta sin pausa quitaría tiempo a los demás hilos, así que se le corta justo antes.
  """
  import types
  import nfc_virtual
  sin_camara()
  nfc_virtual.arrancar(args.broker, args.puerto)
  from lib import DPS, Nfc
  from lib.Factory import init_VGRHBW
  import lib.VGR   # noqa: F401  (importa el resto de la fábrica antes de arrancar ningún hilo)

  Nfc.nfc_init()
  init_VGRHBW()

  class HiloQueCorta(threading.Thread):
    def start(self):
      es_el_ultimo = self._target is DPS.thread_update_dso   # lo que hace thread_DPS justo antes del bucle
      super().start()
      if es_el_ultimo:
        raise SystemExit                                     # acaba solo thread_DPS, sin avisos
  DPS.threading = types.SimpleNamespace(Thread=HiloQueCorta)
  return threading.Thread(target=DPS.thread_DPS, name="thread_DPS", daemon=True)


def preparar_camara(args):
  """La cámara y el semáforo (SSC), como en FactoryMain.py. Devuelve los hilos que hay que lanzar.

  - thread_lights: el semáforo. Mira el estado de las cuatro estaciones, así que con la SSC sola se
    queda en amarillo y verde a la vez, que es su «no lo sé».
  - init_SSC_PTU: busca la referencia y apunta la cámara al almacén. Al acabar, el hilo termina.
    Entre medias se carga la calibración de fábrica, como hace loadFileFactoryCalib().
  - Las órdenes de mover la cámara llegan por `vio/ssc/orden` y las atiende el mqtt_callback4 original.
  """
  import json
  from types import SimpleNamespace
  from escucha import escuchar
  sin_camara()
  if "pynfc" not in sys.modules:      # la SSC sola: VGR.py también importa el lector NFC
    import nfc_virtual
    nfc_virtual.instalar(nfc_virtual.Lector())
  import lib.VGR   # noqa: F401
  from lib import SSC_PTU_Axes1Ref as ptu
  from lib.Factory_Variables import set_init_finished
  from lib.SSC_Lights import thread_lights
  from lib.SSC_Subscriber import mqtt_callback4

  def camara():
    calibracion = json.loads((VSCODE / "data" / "FactoryCalibDefault.json").read_text(encoding="utf-8"))
    def calibrar():
      while ptu.poslist_SSC is None:
        time.sleep(0.01)
      ptu.set_calib_data_SSC([calibracion["SSC"]["poslist"]])
    threading.Thread(target=calibrar, daemon=True).start()
    ptu.init_SSC_PTU()
    set_init_finished(True)     # antes de esto, el programa original no hace caso a las órdenes
    print("[camara] Lista.")

  def orden(texto):
    try:
      mqtt_callback4(SimpleNamespace(payload=texto))
    except (ValueError, KeyError, TypeError):
      logging.warning("Orden de cámara no válida: %r", texto[:100])

  escuchar(args.broker, args.puerto, "camara", TOPIC_CAMARA, orden)
  return threading.Thread(target=thread_lights, name="thread_lights", daemon=True), threading.Thread(target=camara, name="init_SSC_PTU", daemon=True)


def preparar_publicacion(args):
  """Publica el estado de la fábrica igual que la maqueta (`dt/*`), con el Digital_Twin.py original.

  Así una grabación de la virtual y una de la real tienen el mismo formato y se pueden comparar
  (validacion/comparar_fabrica.py). Devuelve el hilo que hay que lanzar.
  """
  from fischertechnik.mqtt.MqttClient import MqttClient
  from lib.Digital_Twin import thread_DigitalTwin
  from lib.Factory_Variables import set_client_local
  cliente = MqttClient(client_id="fabrica-virtual-")
  cliente.connect(host=args.broker, port=args.puerto)
  set_client_local(cliente)
  return threading.Thread(target=thread_DigitalTwin, name="thread_DigitalTwin", daemon=True)


def lanzar_fabrica(args):
  from fischertechnik import factories
  factories.usar_controladores(ESTACIONES[args.estacion])

  # Importar lib.SLD ejecuta lib.controller: crea las E/S de los 6 TXT y arranca vio.
  import lib.SLD as sld

  hilos = []
  toda = args.estacion == "fabrica"
  if args.estacion != "sld":
    preparar_ejes()
  if toda or "hbw" in args.estacion:
    from lib.HBW import thread_HBW
    preparar_almacen(args)
    hilos.append(threading.Thread(target=thread_HBW, name="thread_HBW", daemon=True))
  if toda or "vgr" in args.estacion:
    import pedidos
    preparar_vgr(args).start()    # thread_DPS acaba enseguida: no se vigila como los demás
    from lib.VGR import thread_VGR
    hilos.append(threading.Thread(target=thread_VGR, name="thread_VGR", daemon=True))
    pedidos.arrancar(args.broker, args.puerto)
  elif args.estacion == "hbw":
    import vgr_fingido
    vgr_fingido.arrancar(args.broker, args.puerto)
  if toda or args.estacion == "ssc":
    if args.estacion == "ssc":
      from lib.Axes1Ref import initlib_Axes1Ref
      initlib_Axes1Ref()
    luces, camara = preparar_camara(args)
    camara.start()                # acaba al dejar la cámara en su sitio: no se vigila
    hilos.append(luces)
  if toda or "mpo" in args.estacion:
    from lib.MPO import thread_MPO
    hilos.append(threading.Thread(target=thread_MPO, name="thread_MPO", daemon=True))
  if toda or "sld" in args.estacion:
    hilos.append(threading.Thread(target=sld.thread_SLD, name="thread_SLD", daemon=True))

  if toda:
    preparar_publicacion(args).start()   # espera a que el robot y el almacén estén listos. Si fallara, la fábrica sigue

  print("{} virtual en marcha. Broker {}:{}. Ctrl+C para parar.".format(
    args.estacion.upper(), args.broker, args.puerto))
  for hilo in hilos:
    hilo.start()
  if toda or "sld" in args.estacion:
    aplicar_calibracion_de_fabrica(sld)
  try:
    # Si se cae un hilo se para todo: es más claro que media fábrica en marcha.
    while all(hilo.is_alive() for hilo in hilos):
      hilos[0].join(timeout=0.5)
    print("{} ha terminado.".format(", ".join(h.name for h in hilos if not h.is_alive())))
  except KeyboardInterrupt:
    print("Parando {} virtual...".format(args.estacion.upper()))
  finally:
    factories.parar_salidas()
    factories.cerrar()
  return 0


# --- Con --programa: el programa del alumno ---

def _es_del_alumno(archivo, carpeta):
  """True si el archivo es del alumno: está en la carpeta de su programa y no es de la librería."""
  try:
    ruta = Path(archivo).resolve()
  except (OSError, ValueError):
    return False
  if not ruta.is_relative_to(carpeta):
    return False
  return not any(ruta.is_relative_to(p) for p in (VIRTUAL / "fischertechnik", VIRTUAL / "lib", VSCODE))


def mostrar_error(exc, programa, hilo=None):
  """Enseña el error del alumno: su archivo, su línea y el mensaje, sin el ruido de la librería."""
  carpeta = programa.parent
  print(RAYA)
  donde = " (en el hilo {})".format(hilo) if hilo else ""
  if isinstance(exc, SyntaxError) and exc.filename and _es_del_alumno(exc.filename, carpeta):
    # Error de escritura: Python no ha llegado a ejecutar nada.
    print("ERROR en tu programa{}: {}, línea {}".format(donde, Path(exc.filename).name, exc.lineno))
    if exc.text:
      print("    " + exc.text.strip())
    print("{}: {}".format(type(exc).__name__, exc.msg))
  else:
    marcos = [m for m in traceback.extract_tb(exc.__traceback__) if _es_del_alumno(m.filename, carpeta)]
    if marcos:
      ultimo = marcos[-1]
      print("ERROR en tu programa{}: {}, línea {}".format(donde, Path(ultimo.filename).name, ultimo.lineno))
      if ultimo.line:
        print("    " + ultimo.line.strip())
      print("".join(traceback.format_exception_only(exc)).rstrip())
      if len(marcos) > 1:
        print("Camino hasta el error (solo tus archivos):")
        for m in marcos:
          print("  {}, línea {}, en {}".format(Path(m.filename).name, m.lineno, m.name))
    else:
      # El error no pasa por ningún archivo del alumno: se enseña entero.
      print("ERROR al ejecutar tu programa{}:".format(donde))
      print("".join(traceback.format_exception(exc)).rstrip())
  print("La planta se ha parado: motor parado y válvulas y compresor apagados.")
  print(RAYA)


def lanzar_programa(args):
  from fischertechnik import factories

  programa = Path(args.programa).resolve()
  if not programa.is_file():
    print("No encuentro el programa: {}".format(programa))
    return 2

  # Como en el TXT, el programa puede importar archivos que tenga en su misma carpeta.
  sys.path.insert(0, str(programa.parent))

  def error_en_hilo(info):
    """Un hilo del alumno ha fallado: se para todo, igual que si fallara el principal."""
    if issubclass(info.exc_type, SystemExit):
      return
    factories.parar_salidas()
    mostrar_error(info.exc_value, programa, hilo=info.thread.name if info.thread else "?")
    factories.cerrar()
    sys.stdout.flush()
    os._exit(1)

  threading.excepthook = error_en_hilo

  print("Ejecutando tu programa: {}".format(programa))
  print("Broker {}:{}. Ctrl+C para parar.".format(args.broker, args.puerto))
  codigo = 0
  try:
    runpy.run_path(str(programa), run_name="__main__")
    print("Tu programa ha terminado.")
  except SystemExit as fin:
    codigo = fin.code if isinstance(fin.code, int) else (0 if fin.code is None else 1)
    print("Tu programa ha terminado (sys.exit).")
  except KeyboardInterrupt:
    print("Programa parado con Ctrl+C.")
  except BaseException as exc:
    # Primero se para la planta y después se explica el error.
    factories.parar_salidas()
    mostrar_error(exc, programa)
    codigo = 1
  finally:
    factories.parar_salidas()
    factories.cerrar()
  return codigo


def main(argv=None):
  parser = argparse.ArgumentParser(description="Programa de control sobre la librería fischertechnik virtual")
  parser.add_argument("--programa", help="programa del alumno (.py). Sin él se lanza el código original de la fábrica")
  parser.add_argument("--estacion", choices=sorted(ESTACIONES), default="sld",
                      help="qué estación original se lanza sin --programa (por defecto sld)")
  parser.add_argument("--broker", default="localhost", help="host del broker MQTT (por defecto localhost)")
  parser.add_argument("--puerto", type=int, default=1883, help="puerto del broker (por defecto 1883)")
  parser.add_argument("--log", default="INFO", choices=["WARNING", "INFO", "DEBUG", "TRACE", "TRACE0"],
                      help="nivel de log (por defecto INFO; DEBUG enseña los pasos de SLD.py)")
  args = parser.parse_args(argv)

  preparar(args)
  if args.programa:
    return lanzar_programa(args)
  return lanzar_fabrica(args)


if __name__ == "__main__":
  sys.exit(main())
