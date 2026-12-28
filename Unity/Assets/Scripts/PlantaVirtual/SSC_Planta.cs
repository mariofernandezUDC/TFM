// SSC_Planta.cs · La planta virtual de la cámara y el semáforo (SSC) (D007, D006.10).
//
// Igual que las demás plantas: lee las salidas (TXT 0), mueve la planta con ellas, mide los sensores y
// escribe las entradas.
//
//   - Cámara: dos ejes con encoder, giro e inclinación. Las posiciones las manda SSC_PTU.py, en pasos.
//   - Semáforo: rojo, amarillo y verde. Lo enciende SSC_Lights.py según el estado de las estaciones.
//   - LDR: un valor fijo. El programa solo lo publica.
//
// Una persona mueve la cámara desde el panel de la maqueta. Aquí: flechas (10° cada vez), Inicio (al
// centro) y Fin (aparcar). La orden va por vio/ssc/orden y la atiende la función original. Mientras la cámara se
// mueve no se mandan más: el programa original pierde la posición si le llega otra a mitad.
//
// Tecla C: enseña en una esquina lo que ve la cámara. Apagada no cuesta nada; encendida, dibuja la escena otra vez.

using UnityEngine;
using UnityEngine.InputSystem;

namespace PlantaVirtual
{
    [DefaultExecutionOrder(-50)] // antes que los PuenteVio, que hacen la foto de las entradas en su Update
    public class SSC_Planta : MonoBehaviour
    {
        private const float PasoMaximo_s = 0.005f;
        private const float AvanceMaximoPorFrame_s = 0.020f;
        public const string TopicOrden = "vio/ssc/orden";

        [Header("Referencias")]
        public ParametrosSSC parametros;
        public VirtualIO_TXT0 io;

        [Header("Objetos de la escena")]
        [Tooltip("Soporte que gira (Y local)")] public Transform ejeGiro;
        [Tooltip("Hijo del giro: soporte que se inclina (Z local)")] public Transform ejeInclinacion;
        [Tooltip("Hija de la inclinación: lo que ve la cámara (tecla C)")] public Camera vista;
        public Light ledRojo;
        public Light ledAmarillo;
        public Light ledVerde;
        public Light ledConexion;
        [Tooltip("Tapas de color de los cuatro LED: rojo, amarillo, verde y conexión. Apagadas se oscurecen, para que se distingan")] public Renderer[] tapas;

        [Header("Ejes")]
        public EjeEncoder giro = new EjeEncoder("giro");
        public EjeEncoder inclinacion = new EjeEncoder("inclinación");

        [Header("Diagnóstico")]
        [SoloLectura, Tooltip("Tiempo simulado de la planta, s")] public double tiempoPlanta_s;
        [SoloLectura, Tooltip("Frames que duraron más de 20 ms y se simularon como 20 ms")] public int framesRecortados;
        public RegistroPlanta registro = new RegistroPlanta();

        private const float BrilloTapaApagada = 0.25f;
        private static readonly int ColorBase = Shader.PropertyToID("_BaseColor");
        private float _intensidad;
        private MaterialPropertyBlock _bloque;

        /// <summary>true si hay un programa moviendo la cámara.</summary>
        public bool Conectado => isActiveAndEnabled && io != null && !io.estadoSeguro;
        public bool EnMarcha => giro.enMarcha || inclinacion.enMarcha;

        void Start()
        {
            var necesarios = new Object[] { parametros, io, ejeGiro, ejeInclinacion, vista, ledRojo, ledAmarillo, ledVerde, ledConexion };
            bool falta = tapas == null || tapas.Length != 4 || System.Array.Exists(tapas, t => t == null);
            foreach (var o in necesarios) falta |= o == null;
            if (falta)
            {
                Debug.LogError("[SSC_Planta] Faltan referencias en el Inspector.");
                enabled = false;
                return;
            }

            var p = parametros;
            giro.Configurar(p.vGiro, p.vGiro, -p.sobrecarreraEjes, p.maxGiro, p.inicialGiro);
            inclinacion.Configurar(p.vInclinacion, p.vInclinacion, -p.sobrecarreraEjes, p.maxInclinacion, p.inicialInclinacion);
            _intensidad = ledVerde.intensity;
            _bloque = new MaterialPropertyBlock();
            vista.fieldOfView = p.campoVision;
            vista.enabled = false;
            Dibujar();
            Luces(io.Salidas);
        }

        void Update()
        {
            LeerTeclas();
            SalidasTXT0 s = io.Salidas;
            if (Time.deltaTime > AvanceMaximoPorFrame_s) framesRecortados++;
            float dt = Mathf.Min(Time.deltaTime, AvanceMaximoPorFrame_s);
            int pasos = Mathf.Max(1, Mathf.CeilToInt(dt / PasoMaximo_s));
            for (int i = 0; i < pasos; i++) Paso(dt / pasos, s);
            Dibujar();
            Luces(s);
            io.EscribirEntradas(i1: giro.posicion <= 0.0, i2: inclinacion.posicion <= 0.0,
                                i3: Mathf.RoundToInt(parametros.resistenciaLdr), c1: giro.cuenta, c2: inclinacion.cuenta);
            registro.Muestrear(tiempoPlanta_s, Firma());
        }

        private void Paso(float dt, SalidasTXT0 s)
        {
            tiempoPlanta_s += dt;
            if (giro.Avanzar(dt, s.M1)) Evento($"giro parado en {giro.posicion:F1} pasos");
            if (inclinacion.Avanzar(dt, s.M2)) Evento($"inclinación parada en {inclinacion.posicion:F1} pasos");
        }

        private void Dibujar()
        {
            var p = parametros;
            ejeGiro.localRotation = Quaternion.Euler(0f, p.anguloGiro0 + (float)giro.posicion * p.gradosPorPasoGiro, 0f);
            // Los 180° son la orientación del modelo, como en ControladorCamaraSSC.
            ejeInclinacion.localRotation = Quaternion.Euler(0f, 180f, p.anguloInclinacion0 + (float)inclinacion.posicion * p.gradosPorPasoInclinacion);
        }

        private void Luces(SalidasTXT0 s)
        {
            Luz(ledRojo, tapas[0], s.O6); Luz(ledAmarillo, tapas[1], s.O7); Luz(ledVerde, tapas[2], s.O8); Luz(ledConexion, tapas[3], s.O5);
        }

        private void Luz(Light led, Renderer tapa, int brillo)
        {
            Color c = tapa.sharedMaterial.GetColor(ColorBase) * Mathf.Lerp(BrilloTapaApagada, 1f, brillo / 512f);
            c.a = 1f;
            _bloque.SetColor(ColorBase, c);
            tapa.SetPropertyBlock(_bloque);
            led.enabled = brillo > 0;
            led.intensity = _intensidad * brillo / 512f;
        }

        // ── La persona que mueve la cámara ────────────────────────────────────

        /// <summary>Manda una orden al programa original (relmove_left, relmove_right, relmove_up, relmove_down,
        /// home, park, hbw…). false si no hay programa o si la cámara aún se mueve.</summary>
        public bool Ordenar(string cmd, int grados = 0)
        {
            if (!Application.isPlaying || !Conectado) return false;
            if (EnMarcha)
            {
                Debug.LogWarning("[SSC_Planta] La cámara aún se está moviendo.");
                return false;
            }
            Evento($"orden: {cmd} {grados}");
            return io.Publicar(TopicOrden, $"{{\"cmd\": \"{cmd}\", \"degree\": {grados}}}");
        }

        private void LeerTeclas()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.cKey.wasPressedThisFrame) vista.enabled = !vista.enabled;
            if (!Conectado) return;
            if (k.leftArrowKey.wasPressedThisFrame) Ordenar("relmove_left", 10);
            else if (k.rightArrowKey.wasPressedThisFrame) Ordenar("relmove_right", 10);
            else if (k.upArrowKey.wasPressedThisFrame) Ordenar("relmove_up", 10);
            else if (k.downArrowKey.wasPressedThisFrame) Ordenar("relmove_down", 10);
            else if (k.homeKey.wasPressedThisFrame) Ordenar("home");
            else if (k.endKey.wasPressedThisFrame) Ordenar("park");
        }

        // ── Registro ──────────────────────────────────────────────────────────

        public const string CabeceraRegistro = "t_s;tipo;I1;I2;M1;M2;O5;O6;O7;O8;seguro;giro;inclinacion;detalle";

        private string Firma()
        {
            string B(bool b) => RegistroPlanta.B(b);
            string M(SalidaMotorEncoder m) => m.motor.running ? (m.motor.dir == "CCW" ? "-" : "") + m.motor.speed : "0";
            string R(EjeEncoder e) => (Mathf.Round((float)e.posicion / 25f) * 25f).ToString("F0");
            SalidasTXT0 s = io.Salidas;
            return $"{B(io.entradas.I1)};{B(io.entradas.I2)};{M(s.M1)};{M(s.M2)};{s.O5};{s.O6};{s.O7};{s.O8};{B(io.estadoSeguro)};{R(giro)};{R(inclinacion)}";
        }

        private void Evento(string detalle) => registro.Evento(tiempoPlanta_s, Firma(), detalle);

        /// <summary>Vuelca el registro a un CSV. Sin ruta: en la carpeta de datos de la aplicación.</summary>
        public string VolcarRegistro(string ruta = null)
        {
            if (string.IsNullOrEmpty(ruta))
                ruta = System.IO.Path.Combine(Application.persistentDataPath, "PlantaVirtual",
                                              $"registro_ssc_{System.DateTime.Now:yyyyMMdd_HHmmss}.csv");
            return registro.Volcar(ruta, CabeceraRegistro);
        }
    }
}
