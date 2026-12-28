// PruebaLarga.cs · Muchas piezas seguidas por la fábrica entera, para ver si aguanta (fábrica completa, D013).
//
// Mete piezas y pide otras, mezclando colores, SIN esperar a que acabe la anterior: en cuanto la entrada
// queda libre pone otra, y deja hasta dos pedidos en cola. Así hay varias piezas a la vez en la fábrica.
// La secuencia sale de una semilla: con la misma semilla, la misma secuencia.
//
// Comprueba que cada pedido entrega una pieza de su color, que la SLD la manda a su rampa, que no se cae
// ninguna y que ninguna se queda parada. Al acabar o al primer fallo guarda un resumen y los registros.
//
// Uso: run_virtual.py --estacion fabrica en marcha, Play, esperar 25 s y menú Planta virtual → Prueba larga.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PlantaVirtual.EditorTools
{
    public static class PruebaLarga
    {
        // Lo máximo sin que se guarde ni salga nada: un pedido suelto tarda unos 120 s. No se mide lo que espera cada
        // pedido, porque VGR.py atiende antes a la entrada: mientras sigan llegando piezas, los pedidos esperan.
        private const double Limite_s = 240;
        private const double EsperaRetirar_s = 2;

        private class Pedido { public ColorPieza color; public double t; }

        private static VGR_Planta _vgr;
        private static HBW_Planta _hbw;
        private static string _carpeta;
        private static Queue<string> _pasos;
        private static readonly List<Pedido> _pedidos = new List<Pedido>();
        private static readonly Dictionary<Pieza, double> _entrando = new Dictionary<Pieza, double>();
        private static readonly HashSet<Pieza> _enRampa = new HashSet<Pieza>();
        private static double _t0, _enSalidaDesde, _quietoDesde, _ultimoAvance;
        private static int _guardadas, _entregadas, _maxALaVez, _fallos0, _choques0;

        [MenuItem("Planta virtual/Prueba larga (12 piezas)")]
        private static void Menu() => Debug.Log(Empezar(Path.Combine(Application.dataPath, "../Temp/PruebaLarga"), 12, 1));

        [MenuItem("Planta virtual/Prueba larga (12 piezas)", true)]
        private static bool MenuActivo() => Application.isPlaying;

        /// <summary>Guarda y pide 'piezas' piezas. También se puede llamar desde la línea de comandos.</summary>
        public static string Empezar(string carpeta, int piezas, int semilla)
        {
            _vgr = Object.FindFirstObjectByType<VGR_Planta>();
            if (!Application.isPlaying || _vgr == null || !_vgr.Conectado) return "Falta Play o run_virtual.py --estacion fabrica";
            _hbw = _vgr.hbw;
            _carpeta = carpeta;
            Directory.CreateDirectory(_carpeta);
            File.Delete(Resumen);
            _pasos = Secuencia(piezas, semilla);
            _pedidos.Clear(); _entrando.Clear(); _enRampa.Clear();
            _t0 = _vgr.tiempoPlanta_s;
            _enSalidaDesde = _quietoDesde = -1;
            _ultimoAvance = 0;
            _guardadas = _entregadas = _maxALaVez = 0;
            _fallos0 = _vgr.fallos; _choques0 = _hbw.choques;
            Apuntar($"semilla {semilla}: {string.Join(" ", _pasos)}");
            EditorApplication.update -= Paso;
            EditorApplication.update += Paso;
            return "Prueba larga en marcha: " + Resumen;
        }

        private static string Resumen => Path.Combine(_carpeta, "resumen.txt");

        // "EW" = meter una blanca, "PR" = pedir una roja. Nunca más de 3 de un color ni pedir lo que no hay.
        private static Queue<string> Secuencia(int piezas, int semilla)
        {
            var azar = new System.Random(semilla);
            var dentro = new Dictionary<char, int> { { 'W', 0 }, { 'R', 0 }, { 'B', 0 } };
            var pasos = new Queue<string>();
            int metidas = 0;
            while (metidas < piezas || dentro.Values.Sum() > 0)
            {
                bool meter = metidas < piezas && (dentro.Values.Sum() < 2 || azar.Next(2) == 0);
                var colores = dentro.Where(d => meter ? d.Value < 3 : d.Value > 0).Select(d => d.Key).ToList();
                if (colores.Count == 0) continue;
                char c = colores[azar.Next(colores.Count)];
                dentro[c] += meter ? 1 : -1;
                if (meter) metidas++;
                pasos.Enqueue((meter ? "E" : "P") + c);
            }
            return pasos;
        }

        private static double T => _vgr.tiempoPlanta_s - _t0;

        private static void Apuntar(string linea) => File.AppendAllText(Resumen, linea + "\n");

        private static void Paso()
        {
            if (!Application.isPlaying) { EditorApplication.update -= Paso; return; }
            try { Vigilar(); if (_pasos != null) Lanzar(); }
            catch (System.Exception e) { Acabar("ERROR " + e); }
        }

        private static ColorPieza Color(string paso) =>
            paso[1] == 'W' ? ColorPieza.Blanca : paso[1] == 'R' ? ColorPieza.Roja : ColorPieza.Azul;

        private static void Lanzar()
        {
            if (_pasos.Count == 0) return;
            string paso = _pasos.Peek();
            ColorPieza color = Color(paso);
            if (paso[0] == 'E')
            {
                if (_vgr.Piezas.Any(p => p.estado == EstadoPieza.EnEntrada)) return;
                // Que no haya ya 3 de ese color: contando las que van de camino al almacén.
                if (Guardadas(color) + _entrando.Keys.Count(p => p.ColorReal == color) >= 3) return;
                if (!_vgr.DejarEnEntrada(color)) return;
                _entrando[_vgr.Piezas.Last()] = T;
            }
            else
            {
                if (_pedidos.Count >= 2 || Guardadas(color) - EnCola(color) <= 0) return;
                if (!_hbw.Pedir(false, color)) return;
                _pedidos.Add(new Pedido { color = color, t = T });
            }
            _pasos.Dequeue();
            Apuntar($"{T,7:F1} s  {(paso[0] == 'E' ? "entra" : "se pide")} {color}");
        }

        private static int Guardadas(ColorPieza c) => _hbw.cajas.Count(x => x.estado == EstadoCaja.EnHueco && x.pieza != null && x.pieza.ColorReal == c);

        // Pedidos que aún no han salido del almacén. Los que ya van por la fábrica no cuentan.
        private static int EnCola(ColorPieza c)
        {
            int fuera = Fuera().Count(p => p.ColorReal == c);
            return Mathf.Max(0, _pedidos.Count(p => p.color == c) - fuera);
        }

        // Piezas pedidas que ya han dejado su hueco del almacén.
        private static IEnumerable<Pieza> Fuera() => Object.FindObjectsByType<Pieza>(FindObjectsSortMode.None)
            .Where(p => !_entrando.ContainsKey(p) && !_hbw.cajas.Any(c => c.pieza == p && c.estado == EstadoCaja.EnHueco) && p.estado != EstadoPieza.EnSalida);

        private static void Vigilar()
        {
            var todas = Object.FindObjectsByType<Pieza>(FindObjectsSortMode.None);
            foreach (var p in todas)
            {
                if (p.estado == EstadoPieza.Caida || p.estado == EstadoPieza.EnCesta) { Acabar($"FALLO: {p.name} acaba en {p.estado}"); return; }
                if (p.estado == EstadoPieza.EnRampa && _enRampa.Add(p) && p.cilindroIntentado != p.ColorReal)
                { Acabar($"FALLO: {p.name} es {p.ColorReal} y la SLD la manda a la rampa {p.cilindroIntentado}"); return; }
            }
            if (_vgr.fallos > _fallos0 || _hbw.choques > _choques0) { Acabar("FALLO de la ventosa o choque en el almacén"); return; }

            foreach (var p in _entrando.Keys.ToList())
            {
                var caja = _hbw.cajas.Find(c => c.pieza == p && c.estado == EstadoCaja.EnHueco);
                if (caja != null)
                {
                    Apuntar($"{T,7:F1} s  guardada {p.ColorReal} en el hueco {caja.hueco / 3 + 1}-{caja.hueco % 3 + 1}, en {T - _entrando[p]:F1} s");
                    _entrando.Remove(p);
                    _guardadas++;
                    _ultimoAvance = T;
                }
            }
            _maxALaVez = Mathf.Max(_maxALaVez, _entrando.Count + Fuera().Count());

            Pieza salida = _vgr.Piezas.FirstOrDefault(p => p.estado == EstadoPieza.EnSalida);
            if (salida == null) _enSalidaDesde = -1;
            else if (_enSalidaDesde < 0)
            {
                _enSalidaDesde = T;
                if (_pedidos.Count == 0 || _pedidos[0].color != salida.ColorReal)
                { Acabar($"FALLO: sale una {salida.ColorReal} y se había pedido {(_pedidos.Count == 0 ? "nada" : _pedidos[0].color.ToString())}"); return; }
                Apuntar($"{T,7:F1} s  sale {salida.ColorReal}, a los {T - _pedidos[0].t:F1} s de pedirla");
                _pedidos.RemoveAt(0);
                _entregadas++;
                _ultimoAvance = T;
            }
            else if (T - _enSalidaDesde > EsperaRetirar_s) _vgr.RetirarSalida();
            if (_pedidos.Count + _entrando.Count > 0 && T - _ultimoAvance > Limite_s)
            { Acabar($"FALLO: {Limite_s} s sin que se guarde ni salga nada. Pendientes: {_entrando.Count} por guardar y {_pedidos.Count} pedidas"); return; }

            // El final: todo entregado y el robot quieto 10 s (por si aún le quedara algo por hacer mal).
            bool acabado = _pasos.Count == 0 && _pedidos.Count == 0 && _entrando.Count == 0 && salida == null &&
                           !_vgr.giro.enMarcha && !_vgr.vertical.enMarcha && !_vgr.extension.enMarcha;
            if (!acabado) _quietoDesde = -1;
            else if (_quietoDesde < 0) _quietoDesde = T;
            else if (T - _quietoDesde > 10) Acabar("FIN");
        }

        private static void Acabar(string como)
        {
            EditorApplication.update -= Paso;
            _pasos = null;
            Apuntar($"{T,7:F1} s  {como}. Guardadas {_guardadas}, entregadas {_entregadas}, hasta {_maxALaVez} a la vez. " +
                    $"Fallos de la ventosa {_vgr.fallos - _fallos0}, choques {_hbw.choques - _choques0}");
            _vgr.VolcarRegistro(_carpeta + "/registro_vgr.csv");
            _hbw.VolcarRegistro(_carpeta + "/registro_hbw.csv");
            _vgr.mpo.VolcarRegistro(_carpeta + "/registro_mpo.csv");
            _vgr.sld.VolcarRegistro(_carpeta + "/registro_sld.csv");
            Debug.Log("[PruebaLarga] " + como);
        }
    }
}
