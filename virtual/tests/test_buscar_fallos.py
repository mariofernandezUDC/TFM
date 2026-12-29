"""El aviso de piezas que no llegan (buscar_fallos.py), con los pedidos reales de julio de 2026. Sin broker ni Unity.

A un pedido bueno se le quitan los mensajes de un sensor en adelante, que es lo que se vería si la pieza se cae.

Uso:  py -3.12 -m unittest discover -s virtual/tests -p "test_buscar_fallos.py" -v
"""

import base64
import io
import json
import sys
import tempfile
import unittest
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent.parent
sys.path.insert(0, str(RAIZ / "virtual" / "validacion"))

import buscar_fallos as bf      # noqa: E402
import comparar_fabrica as cf   # noqa: E402
import grabar_fabrica as gf     # noqa: E402

JULIO = sorted((RAIZ / "Unity/Assets/DatosSimulacion").glob("datosPieza*.json"))


def pasar(mensajes, espera=0):
  vigia, fallos = bf.Vigia(), []
  for m in mensajes:
    fallos += vigia.mensaje(*m)
  return fallos + vigia.mirar(mensajes[-1][0] + espera)


def hasta(ruta, hito):
  """El pedido, cortado justo antes de que se cumpla ese momento."""
  mensajes = cf.leer(ruta)
  t = cf.hitos(cf.separar(mensajes)[0])[0][hito]
  return [m for m in mensajes if m[0] < t]


class TestVigia(unittest.TestCase):

  def test_en_los_pedidos_buenos_no_avisa(self):
    self.assertEqual(len(JULIO), 3)
    for ruta in JULIO:
      self.assertEqual(pasar(cf.leer(ruta), espera=600), [], ruta.name)

  def test_dice_que_falta_en_cada_sitio(self):
    for hito, estacion in (("entra al horno", "Robot"), ("entra a clasificar", "Horno"), ("en su rampa", "Clasificadora"),
                           ("chip leído", "Robot"), ("en la salida", "Robot")):
      for ruta in JULIO:
        with self.subTest(hito=hito, archivo=ruta.name):
          fallos = pasar(hasta(ruta, hito), espera=60)
          self.assertEqual([(f["falta"], f["estacion"]) for f in fallos], [(hito, estacion)])
          self.assertIn("«{}»".format(hito), bf.texto(fallos[0]))

  def test_no_avisa_antes_de_tiempo_ni_dos_veces(self):
    mensajes = hasta(JULIO[0], "entra al horno")
    self.assertEqual(pasar(mensajes, espera=1), [])
    vigia = bf.Vigia()
    for m in mensajes:
      vigia.mensaje(*m)
    self.assertEqual(len(vigia.mirar(mensajes[-1][0] + 60)), 1)
    self.assertEqual(vigia.mirar(mensajes[-1][0] + 90), [])

  def test_cada_momento_que_puede_faltar_tiene_explicacion(self):
    for tipo, cadenas in bf.HABITUAL.items():
      for cadena in cadenas:
        self.assertEqual(list(cadena.values()), sorted(cadena.values()))
        for n in list(cadena)[1:]:
          self.assertIn(n, bf.CAUSAS)
        self.assertLessEqual(set(cadena), set(cf.HITOS[tipo]))


class TestFotos(unittest.TestCase):

  def foto(self):
    from PIL import Image
    b = io.BytesIO()
    Image.new("RGB", (320, 240), "red").save(b, "JPEG")
    return b.getvalue()

  def mensaje(self, imagen):
    return json.dumps({"ts": "2026-12-29T09:00:00.000Z", "data": "data:image/jpeg;base64," + base64.b64encode(imagen).decode()}).encode()

  def test_la_foto_de_la_planta_se_guarda_aparte(self):
    with tempfile.TemporaryDirectory() as c:
      carpeta = Path(c) / "x_fotos"
      p = json.loads(gf.linea(1000.5, "i/cam", False, self.mensaje(self.foto()), carpeta))["payload"]
      self.assertEqual((carpeta / p["foto"]).read_bytes(), self.foto())
      self.assertNotIn("data", p)

  def test_un_mensaje_raro_no_rompe_la_grabacion(self):
    with tempfile.TemporaryDirectory() as c:
      for carga in (b"x", b"[]", b"{}", b'{"ts":"a","data":5}', b'{"ts":"a","data":"data:,%%%"}'):
        p = json.loads(gf.linea(1, "i/cam", False, carga, Path(c)))["payload"]
        self.assertEqual(p, {"foto_bytes": len(carga)})

  def test_el_fallo_deja_texto_y_hoja_y_aguanta_una_foto_rota(self):
    f = pasar(hasta(JULIO[0], "entra al horno"), espera=60)[0]
    base = 1_800_000_000 - f["t"]
    f.update({k: f[k] + base for k in ("t", "t_ultimo", "desde", "hasta")}, momentos=[(n, t + base) for n, t in f["momentos"]])
    with tempfile.TemporaryDirectory() as c:
      grabacion = Path(c) / "fabrica_x.jsonl"
      self.assertEqual(bf.guardar_fallo(f, grabacion).suffix, ".txt")     # sin fotos, solo el texto
      fotos = Path(c) / "fabrica_x_fotos"
      fotos.mkdir()
      (fotos / bf.nombre_foto("planta", f["desde"] + 1)).write_bytes(self.foto())
      (fotos / bf.nombre_foto("movil", f["desde"] + 2)).write_bytes(b"\xff\xd8 a medias")
      self.assertEqual(bf.guardar_fallo(f, grabacion).suffix, ".jpg")


if __name__ == "__main__":
  unittest.main(verbosity=2)
