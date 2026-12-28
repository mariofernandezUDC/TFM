"""Escuchar un topic MQTT que no es de los del protocolo `vio` (pedidos y lector NFC)."""

import uuid


def escuchar(broker, puerto, nombre, topic, recibir):
  """Llama a `recibir(texto)` con cada mensaje de `topic`. Devuelve el cliente MQTT."""
  import paho.mqtt.client as mqtt
  from paho.mqtt.enums import CallbackAPIVersion
  cliente = mqtt.Client(callback_api_version=CallbackAPIVersion.VERSION2, client_id="{}-{}".format(nombre, uuid.uuid4().hex[:8]))
  cliente.on_connect = lambda c, *a: c.subscribe(topic)
  cliente.on_message = lambda _c, _d, mensaje: recibir(mensaje.payload)
  cliente.connect(broker, puerto)
  cliente.loop_start()
  return cliente
