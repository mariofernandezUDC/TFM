"""Mueve los dos ejes con encoder del HBW con el código original de la fábrica. Lo lanza test_encoder.py.

Usa HBW_AxesNRef.py y Axes1Ref.py sin cambios: busca la referencia y recorre los tres huecos
en diagonal y la cinta. Escribe una línea JSON por movimiento, con la posición que cree tener.
"""

import argparse
import json
import os
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
import run_virtual                              # noqa: E402

p = argparse.ArgumentParser()
p.add_argument("--broker", default="localhost")
p.add_argument("--puerto", type=int, default=1883)
args = p.parse_args()
args.log = "WARNING"
run_virtual.preparar(args)

from fischertechnik import factories            # noqa: E402
factories.usar_controladores({1})
run_virtual.preparar_ejes_mpo()                 # initlib_Axes2Ref() y os.EX_OK: la horquilla va por final de carrera
from lib import Axes1Ref, HBW_AxesNRef as hbw   # noqa: E402

Axes1Ref.initlib_Axes1Ref()


def decir(donde, t0):
  print("POS " + json.dumps({"donde": donde, "s": round(time.monotonic() - t0, 3), "abspos": Axes1Ref.get_abspos()[3:5]}),
        flush=True)


t = time.monotonic()
hbw.init_HBW()
decir("referencia", t)
for nombre in ("Rack A1", "Rack B2", "Rack C3", "Belt", "Rack A1"):
  t = time.monotonic()
  hbw.moveAbs_HBW_P12_list(hbw.get_pos2_HBW_name(nombre))
  decir(nombre, t)
factories.parar_salidas()
os._exit(0)
