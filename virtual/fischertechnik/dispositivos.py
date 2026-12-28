"""Bornes virtuales del TXT: sensores, actuadores, motores y contadores.

Cada borne pertenece a un controlador. Hay dos casos:
- Controlador con enlace `vio` (el TXT 5, y los TXT 3 y 4 para el MPO): las
  entradas leen de la última imagen de `vio/txtN/in` y las salidas avisan al
  enlace al cambiar, para que publique `vio/txtN/out`.
- Controlador "tonto" (los demás): las entradas devuelven un valor neutro y
  las salidas guardan el valor sin efecto.

Claves de la imagen: entradas `I<n>`, salidas `O<n>`, motores `M<n>` y
contadores `C<n>`, igual que en el Inventario de E/S.
"""

import time

from fischertechnik.controller.Motor import Motor as _MotorBase


class _Altavoz:
  def play(self, archivo, repetir=False):
    pass

  def is_playing(self):
    return False


class Controlador:
  """Un TXT 4.0. `enlace` es None si el controlador es tonto."""

  def __init__(self, numero, enlace=None):
    self.numero = numero
    self.enlace = enlace

  def get_loudspeaker(self):
    """El altavoz del TXT 0 (Sound.py). Aquí no suena."""
    return _Altavoz()

  def __repr__(self):
    return "Controlador(TXT {}, {})".format(self.numero, "vio" if self.enlace else "tonto")


class _Borne:
  def __init__(self, controlador, puerto, prefijo):
    self.controlador = controlador
    self.puerto = puerto
    self.clave = "{}{}".format(prefijo, puerto)
    self.enlace = controlador.enlace


# --- Entradas ---

class _Entrada(_Borne):
  TIPO = bool       # tipo que debe traer la imagen de entradas
  NEUTRO = False    # valor que devuelve un controlador tonto
  PREFIJO = "I"

  def __init__(self, controlador, puerto):
    super().__init__(controlador, puerto, self.PREFIJO)
    if self.enlace is not None:
      self.enlace.registrar_entrada(self.clave, self.TIPO)

  def _leer(self):
    if self.enlace is None:
      return self.NEUTRO
    return self.enlace.leer(self.clave)


class PhotoTransistor(_Entrada):
  """Barrera de luz (fototransistor). True = a oscuras, hay algo delante."""

  def is_dark(self):
    return self._leer()


class MiniSwitch(_Entrada):
  """Final de carrera. get_state() devuelve el estado tal como viaja en la imagen."""

  def get_state(self):
    return self._leer()

  def is_closed(self):
    return bool(self._leer())

  def is_open(self):
    return not self._leer()


class ColorSensor(_Entrada):
  """Sensor de color. get_voltage() en la escala de la API real (D006.4)."""
  TIPO = int
  NEUTRO = 0

  def get_voltage(self):
    return self._leer()


class PhotoResistor(_Entrada):
  """LDR del TXT 0: resistencia en ohmios. Más luz, menos ohmios."""
  TIPO = int
  NEUTRO = 0

  def get_resistance(self):
    return self._leer()


# --- Salidas ---

class _Salida(_Borne):
  def __init__(self, controlador, puerto, prefijo="O"):
    super().__init__(controlador, puerto, prefijo)
    if self.enlace is not None:
      self.enlace.registrar_salida(self.clave, self)

  def _cambiado(self):
    if self.enlace is not None:
      self.enlace.salida_cambiada()


class _OnOff(_Salida):
  def __init__(self, controlador, puerto):
    super().__init__(controlador, puerto)
    self._encendido = False

  def on(self):
    self._encendido = True
    self._cambiado()

  def off(self):
    self._encendido = False
    self._cambiado()

  def valor_vio(self):
    return self._encendido

  def a_cero(self):
    """Apaga sin publicar. Lo usa la parada de seguridad del lanzador."""
    self._encendido = False


class MagneticValve(_OnOff):
  """Electroválvula. on() abre el paso de aire al cilindro."""


class Compressor(_OnOff):
  """Compresor que da presión a las válvulas."""


class Led(_Salida):
  """LED. set_brightness(0..512)."""

  def __init__(self, controlador, puerto):
    super().__init__(controlador, puerto)
    self._brillo = 0

  def set_brightness(self, brillo):
    self._brillo = int(brillo)
    self._cambiado()

  def valor_vio(self):
    return self._brillo

  def a_cero(self):
    self._brillo = 0


# --- Motores ---

class MotorVirtual(_MotorBase, _Salida):
  """Motor. Guarda velocidad, sentido y si está en marcha.

  Imagen en `out` (D006.4): {"speed": 0-512, "dir": "CW"/"CCW", "running": bool}.
  set_speed() no arranca el motor: igual que la API real, hace falta start().
  """

  def __init__(self, controlador, puerto):
    _Salida.__init__(self, controlador, puerto, "M")
    self._velocidad = 0
    self._sentido = _MotorBase.CW
    self._en_marcha = False

  def set_speed(self, velocidad, sentido=_MotorBase.CW):
    self._velocidad = int(velocidad)
    self._sentido = sentido
    self._cambiado()

  def get_speed(self):
    """Velocidad a la que gira AHORA: 0 parado, negativa en sentido CW.

    Sale de las grabaciones reales (dt/hbw/belt y dt/hbw/pos): la cinta da 0 al parar, y con Motor.CW
    el TXT devuelve un número negativo. Solo lo usa Digital_Twin.py, para publicar.
    """
    if not self.is_running():
      return 0
    return -self._velocidad if self._sentido == _MotorBase.CW else self._velocidad

  def start(self):
    self._en_marcha = True
    self._cambiado()

  def stop(self):
    self._en_marcha = False
    self._cambiado()

  def is_running(self):
    return self._en_marcha

  def valor_vio(self):
    return {"speed": self._velocidad, "dir": self._sentido, "running": self._en_marcha}

  def a_cero(self):
    self._velocidad = 0
    self._en_marcha = False


class EncoderMotorVirtual(MotorVirtual):
  """Motor con encoder: se mueve un número de pasos y para solo (D006.10).

  En el TXT, contar los pasos y parar lo hace el firmware, no el programa. Aquí lo hace la
  planta, que es quien sabe dónde está el eje: si parase Python, llegaría unos 20 ms tarde y
  el eje perdería pasos en cada movimiento.

  Cada movimiento es una ORDEN con un número distinto. La planta, al ver un número nuevo, pone
  el contador a cero. Así Python nunca confunde la cuenta de este movimiento con la del anterior,
  aunque se pierda un mensaje.

  Solo cambia la imagen de los motores que tienen contador (`counter.set_motor(motor)`): el M1
  de la SLD, que no lo tiene, viaja como siempre.
  """

  def __init__(self, controlador, puerto):
    super().__init__(controlador, puerto)
    self._contador = None
    self._distancia = None     # None = sin límite: hasta stop()
    # Empieza en un número distinto en cada arranque: Unity puede seguir en Play con la última orden.
    self._orden = int(time.time() * 10) % 1000000000

  def set_distance(self, pasos, *motores):
    """Arranca ya y para solo al llegar a `pasos`. is_running() dice si sigue."""
    self._solo_uno(motores)
    if self.enlace is None:
      return                   # controlador tonto: no hay eje que mover, is_running() da False
    if self._contador is None:
      raise NotImplementedError("{}: set_distance() necesita un contador (set_motor)".format(self.clave))
    self._arrancar(abs(int(pasos)))

  def start(self):
    self._arrancar(None)

  def start_sync(self, *motores):
    """Marcha sin límite, hasta stop_sync(). La fábrica siempre lo usa con un solo motor."""
    self._solo_uno(motores)
    self._arrancar(None)

  def stop_sync(self, *motores):
    self._solo_uno(motores)
    self.stop()

  def is_running(self):
    if self._en_marcha and self._distancia is not None:
      cuenta = self._contador.leer_cuenta()
      # Con otra orden, la planta aún no ha visto este movimiento: sigue pendiente.
      if cuenta["orden"] == self._orden and cuenta["fin"]:
        self.stop()
    return self._en_marcha

  def _arrancar(self, distancia):
    self._distancia = distancia
    self._orden += 1
    self._en_marcha = True
    self._cambiado()

  def _solo_uno(self, motores):
    if motores:
      raise NotImplementedError("{}: mover varios motores sincronizados no lo usa la fábrica".format(self.clave))

  def valor_vio(self):
    imagen = super().valor_vio()
    if self._contador is not None:
      imagen["distance"] = self._distancia
      imagen["orden"] = self._orden
    return imagen


# --- Contadores ---

class MiniSwitchCounter(_Entrada):
  """Final de carrera usado como contador (C1 de la SLD).

  D006.2: C1 viaja como ESTADO del interruptor. SLD.py cuenta los cambios él
  mismo con get_state(). La cuenta no viaja, por eso get_count() no existe en vio.
  """
  PREFIJO = "C"

  def get_state(self):
    return self._leer()

  def get_count(self):
    if self.enlace is not None:
      raise NotImplementedError("{}: la cuenta no viaja en vio, usar get_state() (D006.2)".format(self.clave))
    return 0


class EncoderMotorCounter(_Entrada):
  """Pasos dados por un motor con encoder en el movimiento actual (D006.10).

  Viaja como {"count": pasos, "orden": n, "fin": bool}. La cuenta siempre sube, gire el motor
  hacia donde gire: Axes1Ref.py suma o resta según el sentido.
  """
  PREFIJO = "C"
  TIPO = dict
  NEUTRO = {"count": 0, "orden": 0, "fin": False}

  def __init__(self, controlador, puerto):
    super().__init__(controlador, puerto)
    self.motor = None

  def set_motor(self, motor):
    self.motor = motor
    motor._contador = self

  def leer_cuenta(self):
    return self._leer()

  def get_count(self):
    cuenta = self._leer()
    if self.motor is not None and cuenta["orden"] != self.motor._orden:
      return 0      # movimiento recién pedido: la planta aún no ha puesto el contador a cero
    return cuenta["count"]


class PhotoTransistorCounter(_Entrada):
  """Fototransistor en una entrada de contador (C4 del VGR). DPS.py solo usa is_dark()."""
  PREFIJO = "C"

  def is_dark(self):
    return self._leer()

  def get_state(self):
    return self._leer()

  def get_count(self):
    if self.enlace is not None:
      raise NotImplementedError("{}: la cuenta no viaja en vio, usar is_dark()".format(self.clave))
    return 0


# --- I2C y USB: no viajan por vio ---

class EnvironmentSensor(_Borne):
  """Sensor ambiental BME680 del TXT 0. Mide siempre lo mismo: ninguna estación decide nada con él.

  Valores de las grabaciones reales (i/bme680, julio de 2026). Son 4 °C más que lo publicado, porque
  SSC_Publisher.py resta 4: el sensor está junto al procesador y se calienta.
  """

  def __init__(self, controlador, puerto):
    super().__init__(controlador, puerto, "I2C")

  def add_change_listener(self, magnitud, funcion):
    """SSC_Publisher.py lo llama al importarse. Aquí la medida no cambia nunca."""

  def get_temperature(self):
    return 32.5

  def get_humidity(self):
    return 42.0

  def get_pressure(self):
    return 1017.8

  def get_indoor_air_quality_as_number(self):
    return 0

  def get_accuracy(self):
    return 2


class Camera(_Borne):
  """Cámara USB del TXT 0. Se mueve (SSC), pero no da imágenes a Python."""

  def __init__(self, controlador, puerto):
    super().__init__(controlador, puerto, "USB")

  def add_change_listener(self, magnitud, funcion):
    """Como en el sensor ambiental: nunca hay imagen nueva."""
