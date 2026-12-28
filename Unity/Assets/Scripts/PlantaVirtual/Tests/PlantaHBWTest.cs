// PlantaHBWTest.cs · Tests de PlayMode del almacén virtual (HBW).
//
// Encoder_*            El eje con encoder solo: para en el paso exacto, cuenta igual en los dos
//                      sentidos, no cuenta contra el tope y se pone a cero con cada orden (D006.10).
// Out_*                Un out del TXT 1 sin distance u orden no se acepta.
// Hbw_GuardaYSaca…     Ciclo completo con el HBW.py original: guarda una pieza roja y la saca.
//                      Tarda ~100 s y necesita Mosquitto en el 1883.
//
// Usa reflexión por lo mismo que LanzadorProgramaTest.cs.

using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace PlantaVirtual.Tests
{
    public class PlantaHBWTest
    {
        private static Type Tipo(string nombre) =>
            Type.GetType("PlantaVirtual." + nombre + ", Assembly-CSharp", throwOnError: true);

        private static object Leer(object o, string miembro)
        {
            var f = o.GetType().GetField(miembro);
            return f != null ? f.GetValue(o) : o.GetType().GetProperty(miembro).GetValue(o);
        }

        private static object Llamar(object o, string metodo, params object[] args) =>
            o.GetType().GetMethod(metodo, BindingFlags.Public | BindingFlags.Instance).Invoke(o, args);

        // ── Eje con encoder ──────────────────────────────────────────────────

        private static object Eje(float inicial)
        {
            object eje = Activator.CreateInstance(Tipo("EjeEncoder"), "prueba");
            Llamar(eje, "Configurar", 200f, 100f, -20f, 1000f, inicial);
            return eje;
        }

        private static void Mover(object eje, string dir, int distance, int orden, float segundos)
        {
            object motor = Activator.CreateInstance(Tipo("SalidaMotor"), 512, dir, true);
            object salida = Activator.CreateInstance(Tipo("SalidaMotorEncoder"), motor, distance, orden);
            for (float t = 0f; t < segundos; t += 0.005f) Llamar(eje, "Avanzar", 0.005f, salida);
        }

        private static void Comprobar(object eje, double posicion, int count, int orden, bool fin)
        {
            object c = Leer(eje, "cuenta");
            Assert.AreEqual(posicion, (double)Leer(eje, "posicion"), 0.01, "posición");
            Assert.AreEqual(count, (int)Leer(c, "count"), "count");
            Assert.AreEqual(orden, (int)Leer(c, "orden"), "orden");
            Assert.AreEqual(fin, (bool)Leer(c, "fin"), "fin");
        }

        [Test]
        public void Encoder_ParaEnElPasoExacto_YCuentaHaciaArribaEnLosDosSentidos()
        {
            object eje = Eje(0f);
            Mover(eje, "CW", 333, 1, 3f);     // le sobra más de un segundo
            Comprobar(eje, 333, 333, 1, true);
            Mover(eje, "CCW", 33, 2, 1f);     // orden nueva: la cuenta empieza de cero
            Comprobar(eje, 300, 33, 2, true);
        }

        [Test]
        public void Encoder_ContraElTope_NoCuentaNiTermina()
        {
            object eje = Eje(950f);
            Mover(eje, "CW", 200, 1, 2f);
            Comprobar(eje, 1000, 50, 1, false);
        }

        [Test]
        public void Out_SinOrdenODistance_NoSeAcepta()
        {
            const string bueno = "{\"M1\":{\"speed\":0,\"dir\":\"CW\",\"running\":false}," +
                "\"M2\":{\"speed\":512,\"dir\":\"CW\",\"running\":true,\"distance\":750,\"orden\":3}," +
                "\"M3\":{\"speed\":0,\"dir\":\"CW\",\"running\":false}," +
                "\"M4\":{\"speed\":512,\"dir\":\"CCW\",\"running\":true,\"distance\":null,\"orden\":4}}";
            object s = LeerOut(bueno, out string motivo);
            Assert.IsNotNull(s, motivo);
            Assert.AreEqual(750, (int)Leer(Leer(s, "M2"), "distance"));
            Assert.AreEqual(-1, (int)Leer(Leer(s, "M4"), "distance"), "null = sin límite");
            Assert.AreEqual(4, (int)Leer(Leer(s, "M4"), "orden"));

            foreach (string malo in new[] { bueno.Replace(",\"orden\":3", ""), bueno.Replace("\"distance\":750,", ""),
                                            bueno.Replace("750", "-750"), bueno.Replace("750", "7.5"), bueno.Replace("\"orden\":4", "\"orden\":null") })
                Assert.IsNull(LeerOut(malo, out _), malo);
        }

        private static object LeerOut(string json, out string motivo)
        {
            var args = new object[] { json, null };
            object s = Tipo("VirtualIO_TXT1").GetMethod("LeerSalidas").Invoke(null, args);
            motivo = (string)args[1];
            return s;
        }

        // ── Ciclo completo ───────────────────────────────────────────────────

        private Process _python;

        [TearDown]
        public void MatarPython()
        {
            if (_python != null && !_python.HasExited) _python.Kill();
            _python = null;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Hbw_GuardaYSacaUnaPiezaRoja_ConElProgramaOriginal()
        {
            LogAssert.ignoreFailingMessages = true;    // la escena de Adrián escribe errores de MQTT sin configurar
#if UNITY_EDITOR
            var carga = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/PlantaVirtual.unity", new LoadSceneParameters(LoadSceneMode.Single));
            while (!carga.isDone) yield return null;
#endif
            yield return null;
            object planta = Object.FindFirstObjectByType(Tipo("HBW_Planta"));
            Assert.IsNotNull(planta, "No hay HBW_Planta en la escena");
            object io = Leer(planta, "io");

            var inicio = new ProcessStartInfo(RutaPython(), "virtual/run_virtual.py --estacion hbw")
            {
                WorkingDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..")),
                UseShellExecute = false, CreateNoWindow = true,
            };
            inicio.EnvironmentVariables["PYTHONDONTWRITEBYTECODE"] = "1";
            _python = Process.Start(inicio);
            yield return Esperar(() => !(bool)Leer(io, "estadoSeguro"), 20f, "No llega el latido de Python. ¿Está Mosquitto en marcha en el 1883?");
            yield return new WaitForSecondsRealtime(1f);    // que el VGR fingido se haya suscrito

            object roja = Enum.Parse(Tipo("ColorPieza"), "Roja");
            Assert.IsFalse((bool)Llamar(planta, "Pedir", false, roja), "Saca una pieza de un almacén vacío");

            Assert.IsTrue((bool)Llamar(planta, "Pedir", true, roja));
            yield return Esperar(() => HuecoDeLaPieza(planta) >= 0, 100f, "La pieza no llega a su hueco");
            Assert.AreEqual(0, HuecoDeLaPieza(planta), "Con el almacén vacío va al primer hueco (1-1)");

            Assert.IsTrue((bool)Llamar(planta, "Pedir", false, roja));
            yield return Esperar(() => TodasEnSuHueco(planta) && HuecoDeLaPieza(planta) == -1, 80f, "La caja vacía no vuelve a su hueco");
            Assert.AreEqual(0, (int)Leer(planta, "choques"), "choques");
        }

        private IEnumerator Esperar(Func<bool> condicion, float maximo_s, string mensaje)
        {
            float t0 = Time.realtimeSinceStartup;
            while (!condicion())
            {
                Assert.IsFalse(_python.HasExited, "Python ha terminado antes de tiempo");
                Assert.Less(Time.realtimeSinceStartup - t0, maximo_s, mensaje);
                yield return null;
            }
        }

        /// <summary>Hueco en el que está la única pieza. -2 si hay pieza pero no está en un hueco, -1 si no hay pieza.</summary>
        private static int HuecoDeLaPieza(object planta)
        {
            foreach (object c in (IEnumerable)Leer(planta, "cajas"))
                if ((Object)Leer(c, "pieza") != null) return (int)Leer(c, "hueco") >= 0 ? (int)Leer(c, "hueco") : -2;
            return -1;
        }

        private static bool TodasEnSuHueco(object planta)
        {
            foreach (object c in (IEnumerable)Leer(planta, "cajas")) if ((int)Leer(c, "hueco") < 0) return false;
            return true;
        }

        private static string RutaPython()
        {
            var p = Process.Start(new ProcessStartInfo("py", "-3.12 -c \"import sys; print(sys.executable)\"")
                { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true });
            string ruta = p.StandardOutput.ReadToEnd().Trim();
            p.WaitForExit();
            return ruta;
        }
    }
}
