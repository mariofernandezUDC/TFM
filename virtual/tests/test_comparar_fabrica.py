"""El comparador de la fábrica entera, con las grabaciones reales de julio de 2026 (sin broker ni Unity).

Uso:  py -3.12 -m unittest discover -s virtual/tests -p "test_comparar_fabrica.py" -v
"""

import csv
import json
import sys
import tempfile
import unittest
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent.parent
sys.path.insert(0, str(RAIZ / "virtual" / "validacion"))

import comparar_fabrica as cf   # noqa: E402

JULIO = [RAIZ / "Unity/Assets/DatosSimulacion" / "datosPieza{}.json".format(c) for c in ("Blanca", "Roja", "Azul")]


def estirar(ruta, factor, carpeta):
  """La misma grabación, pero `factor` veces más lenta."""
  datos = json.loads(ruta.read_text(encoding="utf-8-sig"))
  for e in datos["eventos"]:
    e["tiempoRelativoSegundos"] *= factor
    carga = json.loads(e["payloadJson"])
    carga.pop("ts", None)              # si no, manda la hora original
    e["payloadJson"] = json.dumps(carga)
  salida = Path(carpeta) / ruta.name
  salida.write_text(json.dumps(datos), encoding="utf-8")
  return salida


class TestJulio(unittest.TestCase):

  def test_un_pedido_por_archivo_con_su_color_y_todos_los_hitos(self):
    ciclos = cf.ciclos_de(JULIO)
    self.assertEqual([(c["tipo"], c["color"], c["faltan"]) for c in ciclos],
                     [("pedir", "blanca", []), ("pedir", "roja", []), ("pedir", "azul", [])])

  def test_los_tramos_van_hacia_delante(self):
    for tipo, _, nombre, r, _, _, _ in cf.comparar(cf.ciclos_de(JULIO), []):
      self.assertTrue(all(x > 0 for x in r), (tipo, nombre, r))

  def test_igual_cumple_y_un_30_por_ciento_mas_lenta_no(self):
    self.assertEqual(cf.main(["--real", *map(str, JULIO), "--virtual", *map(str, JULIO)]), 0)
    with tempfile.TemporaryDirectory() as carpeta:
      lentas = [str(estirar(r, 1.3, carpeta)) for r in JULIO]
      filas = {f[2]: f[5] for f in cf.comparar(cf.ciclos_de(JULIO), cf.ciclos_de(lentas))}
      self.assertEqual(filas["del almacén al horno"], "NO CUMPLE")
      self.assertEqual(cf.main(["--real", *map(str, JULIO), "--virtual", *lentas]), 1)

  def test_solo_compara_los_colores_que_estan_en_las_dos(self):
    filas = {f[2]: f for f in cf.comparar(cf.ciclos_de(JULIO), cf.ciclos_de(JULIO[:1]))}
    self.assertEqual(len(filas["de los cilindros a la rampa"][3]), 1)
    self.assertEqual(filas["de los cilindros a la rampa"][5], "CUMPLE")


class TestOtrosFormatos(unittest.TestCase):
  """La grabación de julio, escrita como la darían InfluxDB y mosquitto_sub, tiene que dar los mismos tiempos."""

  def setUp(self):
    eventos = json.loads(JULIO[0].read_text(encoding="utf-8-sig"))["eventos"]
    self.pares = [(e["topic"], e["payloadJson"]) for e in eventos]
    self.bueno = cf.ciclos_de(JULIO[:1])[0]

  def comprobar(self, ruta):
    ciclos = cf.ciclos_de([ruta])
    self.assertEqual([(c["tipo"], c["color"], c["faltan"]) for c in ciclos], [("pedir", "blanca", [])])
    total = lambda c: c["t"]["en la salida"] - c["t"]["la coge del almacén"]   # noqa: E731
    self.assertAlmostEqual(total(ciclos[0]), total(self.bueno), delta=0.3)

  def test_csv_de_influxdb_con_una_tabla_por_topic(self):
    with tempfile.TemporaryDirectory() as carpeta:
      ruta = Path(carpeta) / "influx.csv"
      with open(ruta, "w", encoding="utf-8", newline="") as f:
        w = csv.writer(f)
        for n, topic in enumerate(sorted({t for t, _ in self.pares})):
          w.writerow(["#datatype", "string", "long", "dateTime:RFC3339", "string", "string", "string", "string"])
          w.writerow(["", "result", "table", "_time", "_value", "_field", "_measurement", "topic"])
          for t, texto in self.pares:
            if t == topic:
              w.writerow(["", "", n, "2026-07-01T00:00:00Z", texto, "payload", "x", t])
              w.writerow(["", "", n, "2026-07-01T00:00:00Z", "true", "active", "x", t])
          f.write("\r\n")
      self.comprobar(ruta)

  def test_mosquitto_sub(self):
    with tempfile.TemporaryDirectory() as carpeta:
      ruta = Path(carpeta) / "sub.txt"
      ruta.write_text("\n".join("{} {}".format(*p) for p in self.pares), encoding="utf-8")
      self.comprobar(ruta)


class TestSeparar(unittest.TestCase):

  @staticmethod
  def caja(t, dir="CW"):
    return t, "dt/hbw/belt", {"belt_speed": 400, "rot_direction": dir, "isTriggeredIn": False, "isTriggeredOut": False}, False

  @staticmethod
  def quieta(t):
    return t, "dt/hbw/belt", {"belt_speed": 0, "rot_direction": "STOP", "isTriggeredIn": False, "isTriggeredOut": False}, False

  def test_la_caja_de_una_entrada_no_es_un_pedido(self):
    dsi = lambda t, v: (t, "dt/dps/dsi", {"dsi_sensor": v}, False)   # noqa: E731
    mensajes = [dsi(0, False), dsi(1, True), dsi(3, False), self.caja(5), self.quieta(9), self.caja(12, "CCW"),
                self.quieta(14), self.caja(40), self.quieta(44), dsi(100, True), self.caja(105)]
    self.assertEqual([c["tipo"] for c in cf.separar(mensajes)], ["guardar", "pedir", "guardar"])

  def test_dos_piezas_seguidas_del_mismo_color_tienen_las_dos_su_color(self):
    ciclo = {"tipo": "guardar", "previos": {"dt/dps/color": {"color": "WHITE"}},
             "mensajes": [(0, "dt/dps/dsi", {"dsi_sensor": True}, False), (9, "dt/dps/color", {"color": "WHITE"}, False)]}
    t, color = cf.hitos(ciclo)
    self.assertEqual((t["color leído"], color), (9, "blanca"))

  def test_lo_retenido_no_abre_un_ciclo(self):
    self.assertEqual(cf.separar([(0, "dt/dps/dsi", {"dsi_sensor": True}, True)]), [])


if __name__ == "__main__":
  unittest.main(verbosity=2)
