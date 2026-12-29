"""La cámara que sigue la pieza (seguir_pieza.py), con un pedido real de julio y una cámara falsa. Sin broker ni Unity.

Uso:  py -3.12 -m unittest discover -s virtual/tests -p "test_seguir_pieza.py" -v
"""

import contextlib
import io
import sys
import unittest
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent.parent
sys.path.insert(0, str(RAIZ / "virtual" / "validacion"))

import comparar_fabrica as cf   # noqa: E402
import seguir_pieza as sp       # noqa: E402

JULIO = sorted((RAIZ / "Unity/Assets/DatosSimulacion").glob("datosPieza*.json"))
LIMITES_PROGRAMA = (1550, 700)      # vscode/lib/Axes1Ref.py


class CamaraFalsa:
  """Dos ejes a 170 pasos/s. Falla si le llega una orden en marcha o si se sale: en la planta eso cierra el programa."""

  def __init__(self, prueba, pos=(1450, 290), atascada=False):
    self.prueba, self.pos, self.meta, self.atascada, self.ordenes = prueba, list(pos), list(pos), atascada, 0

  def orden(self, cmd, grados):
    self.prueba.assertEqual(self.pos, self.meta, "orden con la cámara en marcha")
    self.prueba.assertIsInstance(grados, int)
    self.ordenes += 1
    if self.atascada:
      return
    eje = 0 if cmd in ("relmove_left", "relmove_right") else 1
    self.meta[eje] += grados * 10 * (1 if cmd in ("relmove_right", "relmove_up") else -1)
    self.prueba.assertTrue(0 <= self.meta[eje] <= LIMITES_PROGRAMA[eje], self.meta)

  def avanzar(self, dt):
    for i in (0, 1):
      d = self.meta[i] - self.pos[i]
      self.pos[i] = self.meta[i] if abs(d) <= 170 * dt else self.pos[i] + (170 * dt if d > 0 else -170 * dt)


def llevar(prueba, falsa, destino, segundos=30):
  camara, t = sp.Camara(falsa.orden), 100.0
  camara.posicion(t, dict(zip(("pan", "tilt"), falsa.pos)))
  camara.ir(destino)
  while t < 100 + segundos:
    t += 0.1
    falsa.avanzar(0.1)
    camara.posicion(t, dict(zip(("pan", "tilt"), falsa.pos)))
    if camara.paso(t):
      return t - 100
  return None


class TestCamara(unittest.TestCase):

  def test_llega_a_todas_desde_todas_y_a_tiempo(self):
    for origen in list(sp.POSICIONES.values()) + [(925, 425), (1450, 290), (925, 100)]:
      for destino in sp.POSICIONES.values():
        with self.subTest(origen=origen, destino=destino):
          falsa = CamaraFalsa(self, origen)
          self.assertLess(llevar(self, falsa, destino) or 99, 12)
          for x, d in zip(falsa.pos, destino):
            self.assertLessEqual(abs(x - d), sp.CERCA)

  def test_una_posicion_mal_escrita_no_se_sale_de_los_limites(self):
    llevar(self, CamaraFalsa(self), (9999, -50))

  def test_si_no_se_mueve_deja_de_insistir(self):
    falsa = CamaraFalsa(self, atascada=True)
    with contextlib.redirect_stdout(io.StringIO()):
      self.assertIsNotNone(llevar(self, falsa, (300, 140)))
    self.assertEqual(falsa.ordenes, 2)


class TestSeguidor(unittest.TestCase):

  def test_recorrido_de_un_pedido_real(self):
    for ruta in JULIO:
      seguidor = sp.Seguidor()
      sitios = [s for s in (seguidor.mensaje(*m) for m in cf.leer(ruta)) if s]
      self.assertEqual(sitios, ["robot", "mesa", "clasificadora", "rampas", "robot"], ruta.name)

  def test_todo_a_donde_mira_existe(self):
    self.assertLessEqual(set(sp.MIRAR.values()), set(sp.POSICIONES))
    self.assertLessEqual(set(sp.MIRAR), {n for h in cf.HITOS.values() for n in h})


if __name__ == "__main__":
  unittest.main(verbosity=2)
