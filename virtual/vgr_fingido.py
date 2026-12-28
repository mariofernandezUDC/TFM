"""Hace de VGR para el almacén (HBW), mientras el VGR virtual no exista.

`thread_HBW` no hace nada por su cuenta: espera a que el VGR le pida una caja vacía (para guardar
una pieza) o una pieza de un color. Este módulo hace esas peticiones con las mismas funciones de
`lib/Factory.py` y en el mismo orden que `VGR.py`. La parte física (dejar la pieza en la caja o
cogerla) la hace Unity: HBW_Planta, «VGR fingido».

Los pedidos llegan por MQTT, en `vio/hbw/pedido`: {"accion": "guardar" | "sacar", "color": "WHITE" | "RED" | "BLUE"}.
Los manda Unity con las teclas 7, 8 y 9 (guardar) y Mayús + 7, 8 y 9 (sacar). Se atienden de uno en uno.
"""

import json
import logging
import queue
import threading
import time
import uuid

TOPIC = "vio/hbw/pedido"
COLORES = ("WHITE", "RED", "BLUE")
_ESPERA_S = 90          # más que el ciclo entero (~65 s en la maqueta)

_pedidos = queue.Queue()


def leer_pedido(texto):
  """Devuelve (accion, color), o None si el mensaje no vale."""
  try:
    p = json.loads(texto)
    accion, color = p["accion"], p["color"]
  except (ValueError, TypeError, KeyError):
    return None
  return (accion, color) if accion in ("guardar", "sacar") and color in COLORES else None


def _esperar(leer_ack, valor):
  limite = time.monotonic() + _ESPERA_S
  while leer_ack() != valor:
    if time.monotonic() > limite:
      return False
    time.sleep(0.5)     # sin prisa: cada consulta escribe una línea en el registro
  return True


def _guardar(fabrica, color):
  """Como VGR.py:174-285. Primero pide la caja y después dice qué pieza lleva."""
  fabrica.reqHBW_fetchContainer([time.time(), None, None, False])
  if not _esperar(fabrica.getstate_ackHBW_fetchContainer, 1):
    return False
  fabrica.reqHBW_fetchContainer([time.time(), uuid.uuid4().hex[:8], color, False])
  # 2 = la caja está fuera: aquí el VGR suelta la pieza (en Unity). 3 = guardada.
  return _esperar(fabrica.getstate_ackHBW_fetchContainer, 3)


def _sacar(fabrica, color):
  """Como VGR.py:308-376. 1 = la pieza está fuera, 2 = el almacén va a recoger la caja vacía."""
  fabrica.reqHBW_fetchWP([time.time(), None, color, False])
  return _esperar(fabrica.getstate_ackHBW_fetchWP, 2)


def _atender():
  from lib import Factory as fabrica
  from lib import HBW as hbw
  from lib import HBW_Storage as inventario
  while True:
    accion, color = _pedidos.get()
    # Hasta que el almacén no ha buscado su referencia no hay inventario, y mirarlo daría un error.
    while hbw.get_state_code_HBW() != 1:
      time.sleep(0.5)
    # El inventario se mira cuando toca, no al llegar el pedido: puede haber otros delante.
    if accion == "guardar" and not inventario.can_color_be_stored(color):
      print("[VGR fingido] No se guarda {}: ya hay 3 de ese color.".format(color))
      continue
    if accion == "sacar" and not inventario.get_num_color_stored(color):
      print("[VGR fingido] No hay ninguna pieza {} en el almacén.".format(color))
      continue
    print("[VGR fingido] {} {}".format(accion, color))
    fabrica.init_VGRHBW()       # borra los acuses del pedido anterior
    t0 = time.monotonic()
    bien = (_guardar if accion == "guardar" else _sacar)(fabrica, color)
    # thread_HBW no vuelve a mirar peticiones hasta que acaba: se espera a que esté en reposo (estado 1).
    bien = bien and _esperar(hbw.get_state_code_HBW, 1)
    print("[VGR fingido] {} {}: {} en {:.1f} s".format(accion, color, "hecho" if bien else "SIN RESPUESTA", time.monotonic() - t0))


def arrancar(broker, puerto):
  """Escucha los pedidos y los atiende en un hilo. Devuelve el cliente MQTT."""
  import paho.mqtt.client as mqtt
  from paho.mqtt.enums import CallbackAPIVersion

  def recibir(_cliente, _datos, mensaje):
    pedido = leer_pedido(mensaje.payload)
    if pedido is None:
      logging.warning("Pedido no válido en %s: %r", TOPIC, mensaje.payload[:100])
    else:
      _pedidos.put(pedido)

  cliente = mqtt.Client(callback_api_version=CallbackAPIVersion.VERSION2, client_id="vgr-fingido-" + uuid.uuid4().hex[:8])
  cliente.on_connect = lambda c, *a: c.subscribe(TOPIC)
  cliente.on_message = recibir
  cliente.connect(broker, puerto)
  cliente.loop_start()
  threading.Thread(target=_atender, name="vgr_fingido", daemon=True).start()
  return cliente
