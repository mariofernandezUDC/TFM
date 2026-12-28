"""Lector NFC virtual para el Nfc.py original.

En la maqueta, `lib/Nfc.py` habla con el lector con `pynfc` y con dos librerías de Linux (libnfc y
libfreefare). Aquí se sustituyen solo esas piezas, desde fuera: Nfc.py se ejecuta entero, con sus
mismos bytes en el chip.

- Qué chip hay sobre el lector lo dice la planta por `vio/nfc`: {"uid": "04..."}; "" si no hay
  ninguno. Unity lo repite varias veces por segundo; si calla más de 2 s, es que no hay chip.
- La memoria de cada chip se guarda aquí, por su uid, mientras dure el programa.

El uid lleva 14 cifras, como el de las piezas reales. No puede llevar 8: para VGR.py esa es la
tarjeta que vacía el inventario del almacén (`is_cmd_uid`).
"""

import json
import logging
import sys
import time
import types

from escucha import escuchar

TOPIC = "vio/nfc"
CADUCA_S = 2.0
_PAGINAS = 45           # memoria de un NTAG213: 45 páginas de 4 bytes


class Lector:
  def __init__(self):
    self._uid, self._hora = "", 0.0
    self.chips = {}     # uid -> memoria del chip

  def recibir(self, texto):
    try:
      uid = json.loads(texto)["uid"]
    except (ValueError, TypeError, KeyError):
      uid = None
    if not isinstance(uid, str):
      logging.warning("Mensaje no válido en %s: %r", TOPIC, texto[:100])
      return
    self._uid, self._hora = uid, time.monotonic()

  def uid(self):
    return self._uid if time.monotonic() - self._hora < CADUCA_S else ""

  def memoria(self, uid):
    return self.chips.setdefault(uid, bytearray(_PAGINAS * 4))

  # Lo que usa Nfc.py de libfreefare. Aquí un «tag» es el uid del chip. Negativo = error, como en C.

  def leer(self, tag, desde, hasta, destino):
    if self.uid() != tag:
      return -1         # han quitado la pieza a mitad
    datos = self.memoria(tag)[desde * 4:(hasta + 1) * 4]
    destino[:] = datos
    return len(datos)

  def escribir(self, tag, pagina, bytes4):
    if self.uid() != tag:
      return -1
    self.memoria(tag)[pagina * 4:pagina * 4 + 4] = bytes(bytes4)
    return 0


def _pynfc(lector):
  """El módulo `pynfc`: solo lo que usa Nfc.py."""
  class Nfc:
    pdevice = None

    def __init__(self, log_level=None):
      pass

    def poll(self, modulations=(), times=1, delay=1):
      uid = lector.uid()
      if uid:
        yield types.SimpleNamespace(uid=uid.encode(), type=7)      # 7 = NTAG21x

  m = types.ModuleType("pynfc")
  m.Nfc, m.Desfire, m.Mifare = Nfc, type("Desfire", (), {}), type("Mifare", (), {})
  m.nfc = types.SimpleNamespace(NMT_ISO14443A=1, NBR_424=3)
  return m


def instalar(lector):
  """Pone el lector virtual debajo de lib.Nfc. Hay que llamarlo antes de importar lib.VGR."""
  sys.modules["pynfc"] = _pynfc(lector)
  from lib import Nfc

  def init_freefare_ntag21x():
    vars(Nfc).update(
      NTAG_213=1,
      freefare_get_tags=lambda dispositivo: [lector.uid()] if lector.uid() else [],
      freefare_get_tag_type=lambda tag: 7,
      freefare_free_tags=lambda tags: None,
      freefare_version=lambda: b"virtual",
      nfc_version=lambda: b"virtual",
      ntag21x_connect=lambda tag: 0,
      ntag21x_disconnect=lambda tag: 0,
      ntag21x_get_info=lambda tag: 0,
      ntag21x_get_subtype=lambda tag: 1,
      ntag21x_fast_read=lector.leer,
      ntag21x_write=lector.escribir)

  Nfc.init_freefare_ntag21x = init_freefare_ntag21x
  return Nfc


def arrancar(broker, puerto):
  lector = Lector()
  instalar(lector)
  escuchar(broker, puerto, "nfc-virtual", TOPIC, lector.recibir)
  return lector
