"""Cliente MQTT de la librería del TXT: el que usa la fábrica para publicar en el broker del PC (`dt/*`, `f/i/stock`).

En la maqueta lo crea `MQTT.py` con la dirección del broker. Aquí lo crea `run_virtual.py --estacion fabrica`.
Una diferencia a propósito: nada se publica como retenido. En el broker del PC quedaría guardado el estado de
la última prueba, y la siguiente grabación empezaría con datos viejos.
"""

import uuid


class MqttClient:
  def __init__(self, client_id=""):
    import paho.mqtt.client as mqtt
    from paho.mqtt.enums import CallbackAPIVersion
    self._topics = {}     # topic -> (callback, qos)
    self._cliente = mqtt.Client(callback_api_version=CallbackAPIVersion.VERSION2, client_id=client_id + uuid.uuid4().hex[:8])
    self._cliente.on_connect = lambda c, *a: [c.subscribe(t, qos) for t, (_, qos) in self._topics.items()]

  def connect(self, host, port=1883, user="", password=""):
    if user:
      self._cliente.username_pw_set(user, password)
    self._cliente.connect(host, port)
    self._cliente.loop_start()

  def is_connected(self):
    return self._cliente.is_connected()

  def publish(self, topic, payload, qos=0, retain=False):
    self._cliente.publish(topic, payload, qos=qos)

  def subscribe(self, topic, callback, qos=0):
    self._topics[topic] = (callback, qos)
    self._cliente.message_callback_add(topic, lambda _c, _u, mensaje: callback(mensaje))
    self._cliente.subscribe(topic, qos)
