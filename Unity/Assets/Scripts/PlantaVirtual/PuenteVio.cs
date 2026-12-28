// PuenteVio.cs · Puente de E/S de un TXT con la librería fischertechnik virtual (F0.5; común a todos los TXT desde M3).
//
// Implementa el lado Unity del protocolo vio (02-DOCS/wiki/decisiones/D006 Protocolo vio.md):
//
// - D006.1  Publica en vio/txtN/in la imagen COMPLETA de entradas y recibe por
//           vio/txtN/out la imagen completa de salidas.
// - D006.2  vio/txtN/in sale a 100 Hz REALES, desde un hilo propio. No depende
//           de los FPS del editor ni de Update().
// - D006.3  Si pasan más de 0,5 s sin un out válido: estado seguro (motor parado
//  D006.5   y válvulas cerradas).
// - D006.4  Los valores viajan tal cual los da la API real, sin conversión.
// - D006.8  Si el hilo principal de Unity lleva más de 0,5 s sin avanzar (pausa
//           o cuelgue), deja de enviarse in. Un out inválido se descarta, con
//           aviso limitado, y no renueva la hora.
//
// Este script SOLO comunica. No mueve nada de la escena: eso lo hacen SLD_Planta y MPO_Planta.
// Lo que cambia de un TXT a otro (qué E/S tiene) está en las clases hijas:
// VirtualIO_TXT (TXT 5), VirtualIO_TXT1, VirtualIO_TXT3 y VirtualIO_TXT4.
//
// Usa la misma librería MQTT que el resto del proyecto (Assets/Plugins/M2Mqtt.Net.dll),
// pero con su propia conexión: MQTTClient.cs de Adrián no se toca (D005).

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;
using uPLibrary.Networking.M2Mqtt;
using uPLibrary.Networking.M2Mqtt.Messages;
using Debug = UnityEngine.Debug;

namespace PlantaVirtual
{
    /// <summary>Hace que el Inspector enseñe un campo sin dejar editarlo (ver Editor/SoloLecturaDrawer.cs).</summary>
    public class SoloLecturaAttribute : PropertyAttribute { }

    /// <summary>
    /// Lado Unity del protocolo vio, común a todos los TXT. Cada TXT hereda de aquí y solo
    /// dice qué E/S tiene: su imagen de entradas, cómo se lee su out y cuál es su estado seguro.
    /// </summary>
    public abstract class PuenteVio : MonoBehaviour
    {
        // --- Reglas de D006. Constantes a propósito: D006.6 dice que no se desactivan ni en pruebas. ---
        private const double CADUCIDAD_OUT_S = 0.5;        // D006.3 / D006.5
        private const double HOMBRE_MUERTO_UNITY_S = 0.5;  // D006.8
        private const double INTERVALO_AVISO_S = 2.0;      // Avisos limitados a uno cada 2 s
        private const int HZ_IN = 100;                     // D006.2

        [Header("Conexión")]
        [Tooltip("Broker MQTT local (Mosquitto)")] public string broker = "localhost";
        public int puerto = 1883;
        [Tooltip("Número de TXT: 5 la SLD, 3 y 4 el MPO (D006, D006.9)")] public int numeroTxt = 5;

        public enum OrigenEntradas { Manual, Planta }

        [Header("Entradas (salen por vio/txtN/in a 100 Hz)")]
        [Tooltip("Manual: las cambias tú en el Inspector. Planta: las escribe la planta virtual (SLD_Planta, MPO_Planta) en cada frame y aquí solo se ven (F0.6).")]
        public OrigenEntradas origenEntradas = OrigenEntradas.Manual;

        // --- Lo que cada TXT define ---
        /// <summary>JSON con la imagen completa de entradas (D006.1).</summary>
        protected abstract string JsonEntradas();
        /// <summary>Imagen de salidas (objeto inmutable), o null y el motivo si el mensaje no es válido (D006.8).</summary>
        protected abstract object LeerOut(string texto, out string motivo);
        /// <summary>Imagen con todo parado y cerrado (D006.3).</summary>
        protected abstract object OutSegura { get; }
        /// <summary>Copia al Inspector las salidas que se están aplicando.</summary>
        protected abstract void CopiarSalidas();

        [Header("Diagnóstico")]
        [SoloLectura] public bool conectado;
        [SoloLectura] public bool estadoSeguro = true;
        [SoloLectura, Tooltip("Mensajes in publicados en el último segundo")] public int hzIn;
        [SoloLectura, Tooltip("Mensajes out válidos recibidos en el último segundo")] public int outPorSegundo;
        [SoloLectura, Tooltip("Edad del último out válido, en ms. -1 = todavía ninguno")] public int edadUltimoOutMs = -1;
        [SoloLectura, Tooltip("Edad del último out al entrar en estado seguro (criterio c de F0.5)")] public int edadAlEntrarEnSeguroMs = -1;
        [SoloLectura, Tooltip("false si el hilo principal de Unity lleva más de 0,5 s parado (D006.8)")] public bool enviandoIn;
        [SoloLectura] public int outDescartados;

        /// <summary>Lo último recibido, o el estado seguro. Cada TXT lo ofrece ya con su tipo.</summary>
        protected object OutAplicada => _salidasAplicadas ?? OutSegura;

        // --- Estado compartido entre hilos. Cada referencia se sustituye entera (nunca se modifica). ---
        private volatile string _cargaIn;                 // JSON de entradas, escrito por Update()
        private volatile object _ultimaOut;          // último out válido, escrito por el hilo de red
        private volatile object _salidasAplicadas;        // null = estado seguro
        private long _ticksUltimoUpdate;                  // reloj del último Update() (D006.8)
        private long _ticksUltimoOut = -1;                // reloj del último out válido

        private readonly Stopwatch _reloj = Stopwatch.StartNew();
        private Thread _hilo;
        private volatile bool _parar;
        private MqttClient _cliente;
        private string _topicIn, _topicOut;

        // Contadores para el diagnóstico (los escribe un hilo, los lee Update)
        private volatile int _hzIn, _outPorSegundo, _edadUltimoOutMs = -1, _edadAlEntrarEnSeguroMs = -1, _outDescartados;
        private volatile bool _conectado, _estadoSeguro = true, _enviandoIn;
        private int _outEsteSegundo;                      // solo lo toca el hilo de red (Interlocked)
        private double _tAvisoDescarte = -10;

        // ------------------------------------------------------------------
        // Reloj de 1 ms en Windows (lo mismo que reloj_de_1_ms() de F0.4).
        // Sin esto, Thread.Sleep(1) duerme unos 15,6 ms y no se llega a 100 Hz.
        // ------------------------------------------------------------------
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint ms);
#else
        private static uint timeBeginPeriod(uint ms) { return 0; }
        private static uint timeEndPeriod(uint ms) { return 0; }
#endif

        // ------------------------------------------------------------------
        // Ciclo de vida (hilo principal de Unity)
        // ------------------------------------------------------------------

        void OnEnable()
        {
            _topicIn = $"vio/txt{numeroTxt}/in";
            _topicOut = $"vio/txt{numeroTxt}/out";
            AnotarUpdate();
            _parar = false;
            _hilo = new Thread(BucleVio) { Name = $"vio-txt{numeroTxt}", IsBackground = true };
            _hilo.Start();
        }

        void OnDisable()
        {
            // Al salir de Play se para el hilo. Python dejará de recibir in y,
            // por D006.7, dejará de enviar out.
            _parar = true;
            if (_hilo != null && !_hilo.Join(1000))
                Debug.LogWarning("[vio] El hilo no se ha parado en 1 s.");
            _hilo = null;
        }

        void Update()
        {
            // 1. El hilo principal está vivo (D006.8).
            AnotarUpdate();

            // 2. Foto de las entradas del Inspector. Es un string nuevo cada vez:
            //    el hilo de 100 Hz siempre publica una imagen entera (D006.1).
            _cargaIn = JsonEntradas();

            // 3. Copia al Inspector de lo que pasa en los otros hilos.
            CopiarSalidas();
            conectado = _conectado;
            estadoSeguro = _estadoSeguro;
            hzIn = _hzIn;
            outPorSegundo = _outPorSegundo;
            edadUltimoOutMs = _edadUltimoOutMs;
            edadAlEntrarEnSeguroMs = _edadAlEntrarEnSeguroMs;
            enviandoIn = _enviandoIn;
            outDescartados = _outDescartados;
        }

        private void AnotarUpdate() => Interlocked.Exchange(ref _ticksUltimoUpdate, _reloj.ElapsedTicks);

        private double Segundos(long ticks) => (double)ticks / Stopwatch.Frequency;

        // ------------------------------------------------------------------
        // Hilo propio a 100 Hz: publica in, vigila out y gestiona la conexión.
        // ------------------------------------------------------------------

        private void BucleVio()
        {
            timeBeginPeriod(1);
            try
            {
                long periodo = Stopwatch.Frequency / HZ_IN;
                long siguiente = _reloj.ElapsedTicks;
                long inicioSegundo = siguiente;
                int inEsteSegundo = 0;
                double tProximoIntento = 0;
                bool avisoHombreMuertoDado = false;

                while (!_parar)
                {
                    long ahora = _reloj.ElapsedTicks;

                    // --- Conexión: si no hay, se reintenta cada 2 s sin frenar el resto ---
                    if (_cliente == null || !_cliente.IsConnected)
                    {
                        _conectado = false;
                        if (Segundos(ahora) >= tProximoIntento)
                        {
                            tProximoIntento = Segundos(ahora) + 2.0;
                            Conectar();
                        }
                    }

                    // --- D006.8: ¿el hilo principal de Unity sigue avanzando? ---
                    double edadUpdate = Segundos(ahora - Interlocked.Read(ref _ticksUltimoUpdate));
                    bool unityVivo = edadUpdate <= HOMBRE_MUERTO_UNITY_S;
                    if (!unityVivo && !avisoHombreMuertoDado)
                    {
                        Debug.LogWarning($"[vio] Unity lleva {edadUpdate:F2} s sin avanzar (pausa o cuelgue). " +
                                         $"Dejo de enviar {_topicIn} (D006.8).");
                        avisoHombreMuertoDado = true;
                    }
                    else if (unityVivo && avisoHombreMuertoDado)
                    {
                        Debug.Log($"[vio] Unity vuelve a avanzar. Reanudo {_topicIn}.");
                        avisoHombreMuertoDado = false;
                    }

                    // --- Publicar la imagen de entradas (D006.1, D006.2) ---
                    string carga = _cargaIn;
                    bool enviado = false;
                    if (unityVivo && carga != null && _conectado)
                    {
                        try
                        {
                            _cliente.Publish(_topicIn, Encoding.UTF8.GetBytes(carga),
                                             MqttMsgBase.QOS_LEVEL_AT_MOST_ONCE, false);  // QoS 0, sin retain
                            enviado = true;
                            inEsteSegundo++;
                        }
                        catch (Exception ex)
                        {
                            _conectado = false;
                            Debug.LogWarning($"[vio] Error al publicar {_topicIn}: {ex.Message}");
                        }
                    }
                    _enviandoIn = enviado;

                    // --- Estado seguro si no llega out (D006.3, D006.5) ---
                    VigilarOut(ahora);

                    // --- Contadores por segundo ---
                    if (ahora - inicioSegundo >= Stopwatch.Frequency)
                    {
                        _hzIn = inEsteSegundo;
                        _outPorSegundo = Interlocked.Exchange(ref _outEsteSegundo, 0);
                        inEsteSegundo = 0;
                        inicioSegundo = ahora;
                    }

                    // --- Esperar al siguiente plazo de 10 ms ---
                    // Plazos fijos (siguiente += periodo) para no acumular retraso.
                    siguiente += periodo;
                    long resta;
                    while (!_parar && (resta = siguiente - _reloj.ElapsedTicks) > 0)
                        Thread.Sleep(resta > Stopwatch.Frequency / 500 ? 1 : 0);
                    // Si el hilo se ha atrasado mucho (p. ej. el PC se ha parado), no
                    // recupera enviando ráfagas: vuelve a empezar desde ahora.
                    if (_reloj.ElapsedTicks - siguiente > 5 * periodo)
                        siguiente = _reloj.ElapsedTicks;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[vio] El hilo de 100 Hz se ha parado por un error: {ex}");
            }
            finally
            {
                Desconectar();
                _salidasAplicadas = OutSegura;
                _estadoSeguro = true;
                _conectado = false;
                _enviandoIn = false;
                timeEndPeriod(1);
            }
        }

        private void VigilarOut(long ahora)
        {
            long tOut = Interlocked.Read(ref _ticksUltimoOut);
            double edad = tOut < 0 ? double.PositiveInfinity : Segundos(ahora - tOut);
            _edadUltimoOutMs = tOut < 0 ? -1 : (int)(edad * 1000);

            bool caducado = edad > CADUCIDAD_OUT_S;
            if (caducado)
            {
                if (!_estadoSeguro)
                {
                    _edadAlEntrarEnSeguroMs = (int)(edad * 1000);
                    Debug.LogWarning($"[vio] {edad * 1000:F0} ms sin {_topicOut}. Estado seguro: " +
                                     "motor parado y válvulas cerradas (D006.3).");
                }
                _estadoSeguro = true;
                _salidasAplicadas = OutSegura;
            }
            else
            {
                if (_estadoSeguro)
                    Debug.Log($"[vio] Vuelve {_topicOut}. Salgo del estado seguro.");
                _estadoSeguro = false;
                _salidasAplicadas = _ultimaOut;
            }
        }

        // ------------------------------------------------------------------
        // MQTT (M2Mqtt, la misma DLL que usa MQTTClient.cs de Adrián)
        // ------------------------------------------------------------------

        private void Conectar()
        {
            try
            {
                Desconectar();
                var cliente = new MqttClient(broker, puerto, false, null, null, MqttSslProtocols.None);
                cliente.MqttMsgPublishReceived += AlRecibir;
                string id = $"vio-unity-txt{numeroTxt}-{Guid.NewGuid().ToString("N").Substring(0, 8)}";
                cliente.Connect(id);
                if (!cliente.IsConnected) return;
                cliente.Subscribe(new[] { _topicOut }, new[] { MqttMsgBase.QOS_LEVEL_AT_MOST_ONCE });
                _cliente = cliente;
                _conectado = true;
                Debug.Log($"[vio] Conectado a {broker}:{puerto}. Publico {_topicIn} a {HZ_IN} Hz y escucho {_topicOut}.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[vio] No puedo conectar con {broker}:{puerto} ({ex.Message}). Reintento en 2 s.");
            }
        }

        private void Desconectar()
        {
            var c = _cliente;
            _cliente = null;
            if (c == null) return;
            c.MqttMsgPublishReceived -= AlRecibir;
            try { if (c.IsConnected) c.Disconnect(); } catch { }
        }

        /// <summary>Publica un mensaje suelto por la misma conexión (los pedidos del HBW). No es E/S. false si no se pudo.</summary>
        public bool Publicar(string topic, string json)
        {
            var c = _cliente;
            if (c == null || !c.IsConnected) return false;
            try { c.Publish(topic, Encoding.UTF8.GetBytes(json), MqttMsgBase.QOS_LEVEL_AT_LEAST_ONCE, false); return true; }
            catch (Exception ex)
            {
                Debug.LogWarning($"[vio] Error al publicar {topic}: {ex.Message}");
                return false;
            }
        }

        // Lo llama M2Mqtt desde SU hilo de red. No toca nada de Unity salvo Debug.Log,
        // que se puede llamar desde cualquier hilo.
        private void AlRecibir(object sender, MqttMsgPublishEventArgs e)
        {
            if (e.Topic != _topicOut) return;
            string texto;
            try { texto = Encoding.UTF8.GetString(e.Message); }
            catch { Descartar("no es UTF-8"); return; }

            object s = LeerOut(texto, out string motivo);
            if (s == null) { Descartar(motivo); return; }   // D006.8: no renueva la hora

            _ultimaOut = s;
            Interlocked.Exchange(ref _ticksUltimoOut, _reloj.ElapsedTicks);
            Interlocked.Increment(ref _outEsteSegundo);
        }

        private void Descartar(string motivo)
        {
            _outDescartados++;
            double t = Segundos(_reloj.ElapsedTicks);
            if (t - _tAvisoDescarte >= INTERVALO_AVISO_S)
            {
                _tAvisoDescarte = t;
                Debug.LogWarning($"[vio] {_topicOut} descartado ({motivo}). Total descartados: {_outDescartados}. (D006.8)");
            }
        }
    }

    /// <summary>
    /// Validación estricta de out (D006.4 + D006.8). JsonUtility rellena con valores por defecto
    /// las claves que faltan, así que no sirve para validar: se comprueba cada clave y su tipo con
    /// expresiones regulares sobre el texto. Si algo no cuadra, se descarta la imagen entera.
    /// </summary>
    public static class LectorOut
    {
        private static readonly Regex ReSpeed = new Regex("\"speed\"\\s*:\\s*(-?\\d+)\\s*(,|$)", RegexOptions.Compiled);
        private static readonly Regex ReDir = new Regex("\"dir\"\\s*:\\s*\"(CW|CCW)\"", RegexOptions.Compiled);
        private static readonly Regex ReRunning = new Regex("\"running\"\\s*:\\s*(true|false)\\b", RegexOptions.Compiled);

        public static bool EsObjeto(ref string texto, out string motivo)
        {
            texto = texto?.Trim();
            bool ok = !string.IsNullOrEmpty(texto) && texto[0] == '{' && texto[texto.Length - 1] == '}';
            motivo = ok ? null : "no es un objeto JSON";
            return ok;
        }

        /// <summary>Lee un motor {"speed", "dir", "running"}. false (con el motivo) si no es válido.</summary>
        public static bool Motor(string t, string clave, out SalidaMotor motor, out string motivo)
        {
            motor = default;
            Match m = Regex.Match(t, "\"" + clave + "\"\\s*:\\s*\\{([^{}]*)\\}");
            if (!m.Success) { motivo = $"falta {clave} o no es un objeto"; return false; }
            string cuerpo = m.Groups[1].Value.Trim();
            Match sp = ReSpeed.Match(cuerpo), di = ReDir.Match(cuerpo), ru = ReRunning.Match(cuerpo);
            if (!sp.Success) { motivo = clave + ".speed falta o no es entero"; return false; }
            if (!di.Success) { motivo = clave + ".dir falta o no es \"CW\"/\"CCW\""; return false; }
            if (!ru.Success) { motivo = clave + ".running falta o no es bool"; return false; }
            if (!int.TryParse(sp.Groups[1].Value, out int speed) || speed < 0 || speed > 512)
            { motivo = clave + ".speed fuera de 0–512"; return false; }
            motor = new SalidaMotor(speed, di.Groups[1].Value, ru.Groups[1].Value == "true");
            motivo = null;
            return true;
        }

        private static readonly Regex ReDistance = new Regex("\"distance\"\\s*:\\s*(null|\\d+)\\s*(,|$)", RegexOptions.Compiled);
        private static readonly Regex ReOrden = new Regex("\"orden\"\\s*:\\s*(\\d+)\\s*(,|$)", RegexOptions.Compiled);

        /// <summary>Lee un motor con encoder (D006.10): lo de Motor más distance (entero o null) y orden (entero ≥ 0).</summary>
        public static bool MotorEncoder(string t, string clave, out SalidaMotorEncoder motor, out string motivo)
        {
            motor = SalidaMotorEncoder.Parado;
            if (!Motor(t, clave, out SalidaMotor m, out motivo)) return false;
            string cuerpo = Regex.Match(t, "\"" + clave + "\"\\s*:\\s*\\{([^{}]*)\\}").Groups[1].Value.Trim();
            Match di = ReDistance.Match(cuerpo), or = ReOrden.Match(cuerpo);
            int distance = -1;
            if (!di.Success || (di.Groups[1].Value != "null" && !int.TryParse(di.Groups[1].Value, out distance)))
            { motivo = clave + ".distance falta o no es un entero ni null"; return false; }
            if (!or.Success || !int.TryParse(or.Groups[1].Value, out int orden))
            { motivo = clave + ".orden falta o no es entero"; return false; }
            motor = new SalidaMotorEncoder(m, distance, orden);
            return true;
        }

        public static bool Bool(string t, string clave, out bool valor, out string motivo)
        {
            Match m = Regex.Match(t, "\"" + clave + "\"\\s*:\\s*(true|false)\\b");
            valor = m.Success && m.Groups[1].Value == "true";
            motivo = m.Success ? null : clave + " falta o no es bool";
            return m.Success;
        }

        /// <summary>Entero de 0 a 512: el brillo de un LED (D006.9).</summary>
        public static bool Brillo(string t, string clave, out int valor, out string motivo)
        {
            Match m = Regex.Match(t, "\"" + clave + "\"\\s*:\\s*(\\d+)\\s*[,}]");
            valor = 0;
            bool ok = m.Success && int.TryParse(m.Groups[1].Value, out valor) && valor <= 512;
            motivo = ok ? null : clave + " falta o no es un entero de 0 a 512";
            return ok;
        }
    }

    /// <summary>Un motor tal como viaja en out (D006.4). Inmutable.</summary>
    public readonly struct SalidaMotor
    {
        public readonly int speed;     // 0–512
        public readonly string dir;    // "CW" o "CCW"
        public readonly bool running;

        public SalidaMotor(int speed, string dir, bool running) { this.speed = speed; this.dir = dir; this.running = running; }

        public static readonly SalidaMotor Parado = new SalidaMotor(0, "CW", false);

        /// <summary>Velocidad con signo, de −1 a 1. CW = +. 0 si no está en marcha.</summary>
        public float Fraccion => !running ? 0f : (dir == "CCW" ? -1f : 1f) * speed / 512f;
    }

    /// <summary>Un motor con encoder tal como viaja en out (D006.10). Inmutable.</summary>
    public readonly struct SalidaMotorEncoder
    {
        public readonly SalidaMotor motor;
        public readonly int distance;  // pasos que tiene que dar. -1 = sin límite, hasta que se pare
        public readonly int orden;     // número del movimiento. -1 = ninguno (estado seguro)

        public SalidaMotorEncoder(SalidaMotor motor, int distance, int orden) { this.motor = motor; this.distance = distance; this.orden = orden; }

        public static readonly SalidaMotorEncoder Parado = new SalidaMotorEncoder(SalidaMotor.Parado, -1, -1);
    }
}
