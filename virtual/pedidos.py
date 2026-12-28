"""Los pedidos de la fábrica con el VGR original: "sácame una pieza roja".

En la maqueta el pedido llega por MQTT (`f/o/order`) y lo atiende `mqtt_callback_order()`. Aquí se
llama a esa misma función. El topic es el de vgr_fingido.py, `vio/hbw/pedido`, porque son las mismas
teclas de Unity (Mayús + 7, 8 y 9). «guardar» no es un pedido: se deja la pieza en la entrada.

Diferencia con la maqueta, a propósito: allí un pedido de un color que no hay deja al VGR 50 s
esperando y acaba en error, y dos pedidos seguidos se pisan. Aquí se avisa, y se atienden en fila.
"""

import json
import logging
import queue
import threading
import time
from types import SimpleNamespace

from escucha import escuchar
from vgr_fingido import TOPIC, leer_pedido

_pedidos = queue.Queue()


def _recibir(texto):
  pedido = leer_pedido(texto)
  if pedido is None or pedido[0] != "sacar":
    logging.warning("Pedido no válido en %s: %r", TOPIC, texto[:100])
  else:
    _pedidos.put(pedido[1])


def _atender():
  from lib import Factory as fabrica
  from lib import HBW as hbw
  from lib import HBW_Storage as inventario
  from lib import VGR as vgr
  from lib.MQTT_Subscriber import mqtt_callback_order

  def libres():
    return vgr.get_state_code_VGR() == 1 and hbw.get_state_code_HBW() == 1 and fabrica.getwp_reqHBW_fetchWP() is None

  while True:
    color = _pedidos.get()
    # El VGR pasa un momento por el estado 1 entre dos trabajos: se pide que siga libre 2 s después.
    while not (libres() and (time.sleep(2) or libres())):
      time.sleep(0.5)
    if not inventario.get_num_color_stored(color):
      print("[pedidos] No hay ninguna pieza {} en el almacén.".format(color))
      continue
    print("[pedidos] {}".format(color))
    mqtt_callback_order(SimpleNamespace(payload=json.dumps({"type": color}).encode()))
    time.sleep(3)       # que el VGR y el almacén hayan visto el pedido


def arrancar(broker, puerto):
  escuchar(broker, puerto, "pedidos", TOPIC, _recibir)
  threading.Thread(target=_atender, name="pedidos", daemon=True).start()
