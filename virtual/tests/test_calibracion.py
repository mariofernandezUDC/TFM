"""Calibración de fábrica en la SLD virtual (D012, umbral 1460). No necesita broker ni Unity.

Comprueba aplicar_calibracion_de_fabrica() de run_virtual.py con una SLD falsa que imita
el orden de vscode/lib/SLD.py: el hilo pone 1400 al empezar y set_calib_data_SLD() pone 1460.

Uso:  py -3.12 -m unittest discover -s virtual/tests -p "test_calibracion.py" -v
"""

import sys
import threading
import time
import unittest
from pathlib import Path
from types import SimpleNamespace

VIRTUAL = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(VIRTUAL))

from run_virtual import aplicar_calibracion_de_fabrica  # noqa: E402


def sld_falsa():
  sld = SimpleNamespace(thresh_red_blue=None)

  def set_calib_data_SLD(_data):
    sld.thresh_red_blue = 1460

  sld.set_calib_data_SLD = set_calib_data_SLD
  return sld


class TestCalibracionDeFabrica(unittest.TestCase):

  def test_espera_al_hilo_y_deja_1460(self):
    """Aunque thread_SLD tarde en poner su 1400, al final queda el 1460 de FactoryMain."""
    sld = sld_falsa()

    def thread_sld_lento():
      time.sleep(0.1)
      sld.thresh_red_blue = 1400       # SLD.py:54-55

    threading.Thread(target=thread_sld_lento, daemon=True).start()
    aplicar_calibracion_de_fabrica(sld)
    self.assertEqual(sld.thresh_red_blue, 1460)

  def test_si_el_hilo_no_arranca_avisa(self):
    sld = sld_falsa()
    with self.assertRaises(RuntimeError):
      aplicar_calibracion_de_fabrica(sld, timeout=0.1)


if __name__ == "__main__":
  unittest.main(verbosity=2)
