"""Cliente MQTT de la librería del TXT. `HBW_MQTT.py` solo lo importa; no lo usa.

El cliente local de la fábrica lo crea `FactoryMain.py`, que aquí no se ejecuta: por eso
`get_client_local()` da None y el almacén no publica `f/i/stock`.
"""


class MqttClient:
  def __init__(self, *args, **kwargs):
    raise NotImplementedError("MqttClient virtual: ninguna estación virtual lo necesita todavía")
