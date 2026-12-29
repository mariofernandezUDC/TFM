// VGR_Planta.cs · La planta virtual del robot (VGR) y de la estación de entrada y salida (DPS) (D007, D006.10).
//
// Igual que las demás plantas: lee las salidas (TXT 2), mueve la planta con ellas, mide los sensores y
// escribe las entradas.
//
//   - Tres ejes con encoder: giro, subida y brazo. Las posiciones las manda VGR.py, en pasos.
//   - Ventosa: hay vacío si la válvula (O8) está abierta Y el compresor (O7) lleva un momento encendido.
//     Con vacío coge la pieza que tenga justo debajo; sin él, la suelta donde esté.
//   - La pieza cambia de dueño: entrada → ventosa → caja del HBW → ventosa → bandeja del MPO → (mesa,
//     cinta, SLD) → rampa → ventosa → salida. Cada estación decide si puede darla o recibirla.
//   - Lector NFC: el chip que hay encima se publica en vio/nfc. No es una entrada del TXT, va aparte.
//
// Una persona deja las piezas en la entrada y las retira de la salida. Aquí: teclas 7, 8 y 9 (blanca, roja
// y azul) para dejarlas, y R para retirar. Los pedidos (Mayús + 7, 8, 9) los hace HBW_Planta.
//
// Mismo paso de simulación que la SLD: 5 ms como máximo, y 20 ms como máximo por frame.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PlantaVirtual
{
    [DefaultExecutionOrder(-50)] // antes que los PuenteVio, que hacen la foto de las entradas en su Update
    public class VGR_Planta : MonoBehaviour
    {
        private const float PasoMaximo_s = 0.005f;
        private const float AvanceMaximoPorFrame_s = 0.020f;
        private const float PeriodoNfc_s = 0.2f;
        public const string TopicNfc = "vio/nfc";

        [Header("Referencias")]
        public ParametrosVGR parametros;
        public VirtualIO_TXT2 io;
        public HBW_Planta hbw;
        public MPO_Planta mpo;
        public SLD_Planta sld;

        [Header("Objetos de la escena (guardados con los tres ejes en 0)")]
        public Transform ejeRotacion;
        [Tooltip("Hijo del giro: sube y baja")] public Transform ejeVertical;
        [Tooltip("Hijo del vertical: el brazo, que se extiende hacia su +x")] public Transform ejeExtension;
        [Tooltip("Hija del brazo: la goma que toca la pieza")] public Renderer ventosa;

        [Header("Estación de entrada y salida (DPS)")]
        [Tooltip("plataformaDSI")] public Renderer apoyoEntrada;
        [Tooltip("plataformaDSO")] public Renderer apoyoSalida;
        [Tooltip("Cesta de piezas no válidas (NiO)")] public Renderer apoyoCesta;
        public Renderer sensorColor;
        public Renderer lectorNfc;

        [Header("Ejes")]
        public EjeEncoder giro = new EjeEncoder("giro");
        public EjeEncoder vertical = new EjeEncoder("vertical");
        public EjeEncoder extension = new EjeEncoder("brazo");
        [SoloLectura, Tooltip("Válvula abierta y compresor encendido al menos tiempoPresion")] public bool vacio;

        [Header("Sensores")]
        public BarreraLuzVirtual I7entrada = new BarreraLuzVirtual("I7 entrada (DSI)");
        public BarreraLuzVirtual C4salida = new BarreraLuzVirtual("C4 salida (DSO)");
        [SoloLectura, Tooltip("Chip que hay sobre el lector")] public string uidNfc = "";

        [Header("Diagnóstico")]
        [SoloLectura, Tooltip("Veces que la ventosa ha hecho vacío sin nada debajo, o ha soltado la pieza donde no hay apoyo")] public int fallos;
        [SoloLectura, Tooltip("Tiempo simulado de la planta, s")] public double tiempoPlanta_s;
        [SoloLectura, Tooltip("Frames que duraron más de 20 ms y se simularon como 20 ms")] public int framesRecortados;
        public RegistroPlanta registro = new RegistroPlanta();

        private readonly List<Pieza> _piezas = new List<Pieza>();   // las que tiene el VGR o están en la DPS
        private Pieza _enVentosa;
        private Quaternion _r0;
        private Vector3 _v0, _e0;
        private float _tiempoCompresor, _tiempoNfc, _tiempoSinCoger;
        private string _uidPublicado;
        private int _contadorPiezas;

        public IReadOnlyList<Pieza> Piezas => _piezas;
        public Pieza EnVentosa => _enVentosa;

        /// <summary>true si hay un programa moviendo este robot. Si no, HBW_Planta usa su VGR fingido.</summary>
        public bool Conectado => isActiveAndEnabled && io != null && !io.estadoSeguro;

        void Start()
        {
            var necesarios = new Object[] { parametros, io, hbw, mpo, sld, ejeRotacion, ejeVertical, ejeExtension, ventosa,
                                            apoyoEntrada, apoyoSalida, apoyoCesta, sensorColor, lectorNfc };
            foreach (var o in necesarios)
                if (o == null)
                {
                    Debug.LogError("[VGR_Planta] Faltan referencias en el Inspector.");
                    enabled = false;
                    return;
                }

            var p = parametros;
            _r0 = ejeRotacion.localRotation; _v0 = ejeVertical.localPosition; _e0 = ejeExtension.localPosition;
            giro.Configurar(p.vGiroCW, p.vGiroCCW, -p.sobrecarreraEjes, p.maxGiro, p.inicialGiro);
            vertical.Configurar(p.vVerticalCW, p.vVerticalCCW, -p.sobrecarreraEjes, p.maxVertical, p.inicialVertical);
            extension.Configurar(p.vExtensionCW, p.vExtensionCCW, -p.sobrecarreraEjes, p.maxExtension, p.inicialExtension);
            ColocarBarrera(I7entrada, Encima(apoyoEntrada, p.hazEntrada));
            ColocarBarrera(C4salida, Encima(apoyoSalida, p.hazSalida));
            Dibujar();
        }

        private void ColocarBarrera(BarreraLuzVirtual barrera, Vector3 suelo)
        {
            Vector3 centro = suelo + Vector3.up * (parametros.alturaPieza * 0.0005f);
            Vector3 lado = Vector3.right * (parametros.medioHaz * 0.001f);
            barrera.Colocar(centro - lado, centro + lado);
        }

        void Update()
        {
            LeerTeclas();
            SalidasTXT2 s = io.Salidas;
            if (Time.deltaTime > AvanceMaximoPorFrame_s) framesRecortados++;
            float dt = Mathf.Min(Time.deltaTime, AvanceMaximoPorFrame_s);
            int pasos = Mathf.Max(1, Mathf.CeilToInt(dt / PasoMaximo_s));
            for (int i = 0; i < pasos; i++) Paso(dt / pasos, s);
            _piezas.RemoveAll(p => p == null);
            MedirSensores();
            PublicarNfc();
            registro.Muestrear(tiempoPlanta_s, Firma());
        }

        // ── Un paso de simulación ─────────────────────────────────────────────

        private void Paso(float dt, SalidasTXT2 s)
        {
            tiempoPlanta_s += dt;

            // La ventosa va antes que los ejes: VGR.py abre la válvula y arranca el motor enseguida.
            _tiempoCompresor = s.O7 ? _tiempoCompresor + dt : 0f;
            vacio = s.O8 && s.O7 && _tiempoCompresor >= parametros.tiempoPresion;
            Ventosa(dt);

            if (giro.Avanzar(dt, s.M1)) Evento($"giro parado en {giro.posicion:F1} pasos");
            if (vertical.Avanzar(dt, s.M2)) Evento($"vertical parado en {vertical.posicion:F1} pasos");
            if (extension.Avanzar(dt, s.M3)) Evento($"brazo parado en {extension.posicion:F1} pasos");
            Dibujar();
            if (_enVentosa != null) _enVentosa.ColocarCentro(CentroColgada());
        }

        /// <summary>Lleva los objetos de la escena a la posición de sus ejes.</summary>
        private void Dibujar()
        {
            var p = parametros;
            // El programa cuenta hacia el almacén, y en la escena eso es girar en sentido negativo.
            ejeRotacion.localRotation = _r0 * Quaternion.Euler(0f, -(float)giro.posicion * p.gradosPorPasoGiro, 0f);
            float baja = (float)vertical.posicion * p.mmPorPasoVertical * 0.001f;
            ejeVertical.localPosition = _v0 + ejeVertical.parent.InverseTransformVector(Vector3.down * baja);
            float sale = (float)extension.posicion * p.mmPorPasoExtension * 0.001f;
            ejeExtension.localPosition = _e0 + Vector3.right * (sale / ejeExtension.parent.lossyScale.x);
        }

        // ── Coger y dejar piezas ──────────────────────────────────────────────

        private void Ventosa(float dt)
        {
            if (_enVentosa != null)
            {
                if (!vacio) Soltar();
                return;
            }
            if (!vacio) { _tiempoSinCoger = 0f; return; }

            Vector3 punta = Punta();
            Pieza pieza = _piezas.Find(p => p != null && (p.estado == EstadoPieza.EnEntrada || p.estado == EstadoPieza.EnSalida) && Alcanza(punta, Centro(p)));
            string de = pieza != null ? pieza.estado.ToString() : null;
            if (pieza == null && (pieza = hbw.DarPieza(c => Alcanza(punta, c))) != null) de = "caja del HBW";
            if (pieza == null && (pieza = sld.DarPieza(c => Alcanza(punta, c))) != null) de = "rampa de la SLD";
            if (pieza == null)
            {
                bool avisado = _tiempoSinCoger >= 0.5f;
                _tiempoSinCoger += dt;
                if (!avisado && _tiempoSinCoger >= 0.5f) Fallo("la ventosa hace vacío y no hay ninguna pieza a su alcance");
                return;
            }
            Vector3 centro = Centro(pieza);
            Evento($"{pieza.name}: la ventosa la coge ({de}), a {EnPlanta(punta, centro):F1} mm del centro y {Hueco(punta, centro):F1} mm por encima");
            pieza.CambiarEstado(EstadoPieza.EnVentosa);
            // Se guarda lo descentrada que ha quedado, en ejes del brazo: gira con él.
            pieza.portador = ejeExtension;
            Vector3 d = centro - punta;
            pieza.centroEnPortador = ejeExtension.InverseTransformVector(new Vector3(d.x, 0f, d.z));
            if (!_piezas.Contains(pieza)) _piezas.Add(pieza);
            _enVentosa = pieza;
        }

        private void Soltar()
        {
            Pieza pieza = _enVentosa;
            _enVentosa = null;
            Vector3 centro = Centro(pieza);
            bool Cerca(Vector3 apoyo) => EnPlanta(centro, apoyo) <= parametros.toleranciaDejar && apoyo.y <= centro.y;

            string en = null;
            if (hbw.RecibirPieza(pieza, Cerca)) en = "caja del HBW";
            else if (mpo.RecibirPieza(pieza, Cerca)) en = "bandeja del horno";
            if (en != null)
            {
                _piezas.Remove(pieza);        // ya es de la otra estación
                pieza.portador = en == "caja del HBW" ? null : pieza.portador;
                Evento($"{pieza.name}: la ventosa la deja en: {en}");
                return;
            }
            pieza.portador = null;
            if (Cerca(AsientoSalida) && Libre(EstadoPieza.EnSalida)) Apoyar(pieza, AsientoSalida, EstadoPieza.EnSalida, centro);
            else if (Cerca(AsientoEntrada) && Libre(EstadoPieza.EnEntrada)) Apoyar(pieza, AsientoEntrada, EstadoPieza.EnEntrada, centro);
            else if (Cerca(Encima(apoyoCesta))) Apoyar(pieza, Encima(apoyoCesta), EstadoPieza.EnCesta, centro);
            else
            {
                pieza.CambiarEstado(EstadoPieza.Caida);
                pieza.ColocarCentro(new Vector3(centro.x, mpo.cinta.alturaSuperficie, centro.z));   // solo para que se vea caída
                Fallo($"{pieza.name} se suelta sin nada debajo");
            }
        }

        private void Apoyar(Pieza pieza, Vector3 sitio, EstadoPieza estado, Vector3 desde)
        {
            pieza.CambiarEstado(estado);
            pieza.ColocarCentro(sitio + Vector3.up * (parametros.alturaPieza * 0.0005f));
            Evento($"{pieza.name}: la ventosa la deja ({estado}), a {EnPlanta(desde, sitio):F1} mm de su sitio");
        }

        private bool Libre(EstadoPieza sitio) => !_piezas.Exists(p => p != null && p.estado == sitio);

        private void Fallo(string que)
        {
            fallos++;
            Evento("FALLO, " + que);
            Debug.LogWarning($"[VGR_Planta] {que}.");
        }

        // ── Geometría ─────────────────────────────────────────────────────────

        /// <summary>Centro de la cara de abajo de la goma.</summary>
        public Vector3 Punta()
        {
            Bounds b = ventosa.bounds;
            return new Vector3(b.center.x, b.min.y, b.center.z);
        }

        private static Vector3 Encima(Renderer apoyo)
        {
            Bounds b = apoyo.bounds;
            return new Vector3(b.center.x, b.max.y, b.center.z);
        }

        /// <summary>Punto de una placa a z_mm de su centro, en la cara de arriba.</summary>
        private static Vector3 Encima(Renderer apoyo, float z_mm) => Encima(apoyo) + Vector3.forward * (z_mm * 0.001f);

        // Donde queda la pieza: contra los topes redondos de la placa, no en su centro.
        private Vector3 AsientoEntrada => Encima(apoyoEntrada, parametros.asientoEntrada);
        private Vector3 AsientoSalida => Encima(apoyoSalida, parametros.asientoSalida);

        private Vector3 CentroColgada() =>
            Punta() + Vector3.down * (parametros.alturaPieza * 0.0005f) + ejeExtension.TransformVector(_enVentosa.centroEnPortador);

        private static Vector3 Centro(Pieza p) => p.GetComponent<Renderer>().bounds.center;

        private static float EnPlanta(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude * 1000f;

        /// <summary>mm que quedan entre la punta y la cara de arriba de una pieza.</summary>
        private float Hueco(Vector3 punta, Vector3 centroPieza) => (punta.y - centroPieza.y) * 1000f - parametros.alturaPieza * 0.5f;

        private bool Alcanza(Vector3 punta, Vector3 centroPieza) =>
            EnPlanta(punta, centroPieza) <= parametros.toleranciaAgarre && Mathf.Abs(Hueco(punta, centroPieza)) <= parametros.alturaAgarre;

        // ── Sensores ──────────────────────────────────────────────────────────

        private void MedirSensores()
        {
            Physics.SyncTransforms(); // los Transform se han movido a mano en este frame
            var p = parametros;
            Pieza vista = Sobre(sensorColor, p.radioColor, p.alcanceColor);
            float v = vista == null ? p.tensionSinPieza : vista.ColorReal switch
            {
                ColorPieza.Blanca => p.tensionBlanca,
                ColorPieza.Roja => p.tensionRoja,
                _ => p.tensionAzul,
            };
            Pieza conChip = Sobre(lectorNfc, p.radioNfc, p.alcanceNfc);
            uidNfc = conChip == null ? "" : conChip.Uid;
            io.EscribirEntradas(
                i1: giro.posicion <= 0.0, i2: vertical.posicion <= 0.0, i3: extension.posicion <= 0.0,
                i7: I7entrada.Medir(), i8: Mathf.RoundToInt(v),
                c1: giro.cuenta, c2: vertical.cuenta, c3: extension.cuenta,
                c4: C4salida.Medir());
        }

        /// <summary>La pieza que hay sobre un sensor que mira hacia arriba, o null. Solo puede estar ahí la de la ventosa.</summary>
        private Pieza Sobre(Renderer sensor, float radio, float alcance)
        {
            if (_enVentosa == null) return null;
            Vector3 c = Centro(_enVentosa), s = Encima(sensor);
            float altura = (c.y - s.y) * 1000f - parametros.alturaPieza * 0.5f;
            return EnPlanta(c, s) <= radio && altura >= -1f && altura <= alcance ? _enVentosa : null;
        }

        /// <summary>Al cambiar el chip, y si no cada 0,2 s: así nfc_virtual.py sabe que seguimos aquí.</summary>
        private void PublicarNfc()
        {
            _tiempoNfc += Time.unscaledDeltaTime;
            if (uidNfc == _uidPublicado && _tiempoNfc < PeriodoNfc_s) return;
            _tiempoNfc = 0f;
            if (io.Publicar(TopicNfc, $"{{\"uid\": \"{uidNfc}\"}}")) _uidPublicado = uidNfc;
        }

        void OnDrawGizmos()
        {
            if (!Application.isPlaying) return;
            I7entrada.DibujarGizmo();
            C4salida.DibujarGizmo();
        }

        // ── La persona que deja y retira piezas ───────────────────────────────

        /// <summary>Deja una pieza en la entrada (DSI). false si hay otra o si está el robot encima.</summary>
        public bool DejarEnEntrada(ColorPieza color)
        {
            if (!Application.isPlaying || !enabled) return false;
            if (!Libre(EstadoPieza.EnEntrada))
            {
                Debug.LogWarning("[VGR_Planta] Ya hay una pieza en la entrada.");
                return false;
            }
            var go = new GameObject($"Pieza{color}_DSI{++_contadorPiezas}");
            go.transform.SetParent(transform, true);
            go.transform.localScale = Vector3.one * sld.escalaMallaPieza;
            go.AddComponent<MeshFilter>().sharedMesh = sld.mallaPieza;
            go.AddComponent<MeshRenderer>();
            go.AddComponent<BoxCollider>(); // se ajusta a la malla; lo usan los raycasts de las barreras
            var pieza = go.AddComponent<Pieza>();
            pieza.Inicializar(color, sld.materialPieza);
            pieza.EmpezarEn(EstadoPieza.EnEntrada);
            pieza.ColocarCentro(AsientoEntrada + Vector3.up * (parametros.alturaPieza * 0.0005f));
            _piezas.Add(pieza);
            Evento($"{go.name}: dejada en la entrada, chip {pieza.Uid}");
            return true;
        }

        /// <summary>Retira la pieza terminada de la salida (DSO). false si no hay.</summary>
        public bool RetirarSalida()
        {
            Pieza pieza = _piezas.Find(p => p != null && p.estado == EstadoPieza.EnSalida);
            if (pieza == null) return false;
            Evento($"{pieza.name}: retirada de la salida");
            _piezas.Remove(pieza);
            Destroy(pieza.gameObject);
            return true;
        }

        public void QuitarTodas()
        {
            foreach (var p in _piezas) if (p != null) Destroy(p.gameObject);
            _piezas.Clear();
            _enVentosa = null;
            Evento("quitar todas");
        }

        private void LeerTeclas()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.rKey.wasPressedThisFrame) RetirarSalida();
            if (k.digit0Key.wasPressedThisFrame) QuitarTodas();
            if (!Conectado || k.shiftKey.isPressed) return;     // sin programa del VGR, las teclas 7 a 9 son del almacén
            if (k.digit7Key.wasPressedThisFrame) DejarEnEntrada(ColorPieza.Blanca);
            if (k.digit8Key.wasPressedThisFrame) DejarEnEntrada(ColorPieza.Roja);
            if (k.digit9Key.wasPressedThisFrame) DejarEnEntrada(ColorPieza.Azul);
        }

        // ── Registro ──────────────────────────────────────────────────────────

        public const string CabeceraRegistro = "t_s;tipo;I1;I2;I3;I7;I8;C4;M1;M2;M3;O7;O8;seguro;giro;vertical;brazo;detalle";

        private string Firma()
        {
            string B(bool b) => RegistroPlanta.B(b);
            string M(SalidaMotorEncoder m) => m.motor.running ? (m.motor.dir == "CCW" ? "-" : "") + m.motor.speed : "0";
            string R(EjeEncoder e) => (Mathf.Round((float)e.posicion / 25f) * 25f).ToString("F0");   // con el eje en marcha, una línea cada 25 pasos
            EntradasTXT2 e2 = io.entradas; SalidasTXT2 s = io.Salidas;
            return $"{B(e2.I1)};{B(e2.I2)};{B(e2.I3)};{B(e2.I7)};{e2.I8};{B(e2.C4)};{M(s.M1)};{M(s.M2)};{M(s.M3)};{B(s.O7)};{B(s.O8)};" +
                   $"{B(io.estadoSeguro)};{R(giro)};{R(vertical)};{R(extension)}";
        }

        private void Evento(string detalle) => registro.Evento(tiempoPlanta_s, Firma(), detalle);

        /// <summary>Vuelca el registro a un CSV. Sin ruta: en la carpeta de datos de la aplicación.</summary>
        public string VolcarRegistro(string ruta = null)
        {
            if (string.IsNullOrEmpty(ruta))
                ruta = System.IO.Path.Combine(Application.persistentDataPath, "PlantaVirtual",
                                              $"registro_vgr_{System.DateTime.Now:yyyyMMdd_HHmmss}.csv");
            return registro.Volcar(ruta, CabeceraRegistro);
        }
    }
}
