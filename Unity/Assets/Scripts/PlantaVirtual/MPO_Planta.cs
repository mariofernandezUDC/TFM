// MPO_Planta.cs · La planta virtual del MPO: horno, brazo, mesa giratoria, fresa y cinta de salida (M3, D007).
//
// Hace lo mismo que SLD_Planta para la SLD: lee las salidas (aquí de DOS controladores, TXT 3 y
// TXT 4), mueve la planta con ellas, mide los sensores y escribe las entradas de los dos.
//
// Diseño de Mario (2026-12-14, nota «MPO - Horno y mesa giratoria»):
//   1. Neumática A: un cilindro sale si su válvula está en ON Y hay aire. Sin aire, vuelve por muelle.
//      El compresor es el del TXT 4 y da aire también al TXT 3.
//   2. Ventosa A: agarra mientras la válvula de vacío está en ON Y hay aire. Sin aire, la pieza se cae.
//   3. Pieza cinemática: va pegada a lo que la lleva, con un traspaso explícito entre uno y otro:
//      bandeja → ventosa → mesa → (expulsor) → cinta de salida → cinta de la SLD.
//
// Las piezas entran SOLO por la bandeja, con ella fuera: las deja el VGR (RecibirPieza), o a mano con los
// botones del Inspector o las teclas 4 (blanca), 5 (roja) y 6 (azul). La 0 quita todas.
//
// Mismo paso de simulación que la SLD: 5 ms como máximo, y 20 ms como máximo por frame.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PlantaVirtual
{
    [DefaultExecutionOrder(-50)] // antes que los PuenteVio, que hacen la foto de las entradas en su Update
    public class MPO_Planta : MonoBehaviour
    {
        private const float PasoMaximo_s = 0.005f;
        private const float AvanceMaximoPorFrame_s = 0.020f;

        [Header("Referencias")]
        public ParametrosMPO parametros;
        public VirtualIO_TXT3 ioHorno;
        public VirtualIO_TXT4 ioMesa;
        [Tooltip("Cinta de salida (CintaTransportadora_EntradaSLD), con topeFinal = false")] public CintaVirtual cinta;
        [Tooltip("La SLD, que recibe la pieza al final de la cinta de salida. Sin ella, la pieza se queda en el borde.")] public SLD_Planta sld;

        [Header("Objetos de la escena")]
        [Tooltip("Horno_BasePonerPieza")] public Transform bandeja;
        [Tooltip("PlataformaHorno, hija de la bandeja: el plato donde va la pieza")] public Transform platoBandeja;
        [Tooltip("PuertaHorno_Vertical")] public Transform puerta;
        public Light luzHorno;
        [Tooltip("Brazo_MovHorizontal")] public Transform brazoHorizontal;
        [Tooltip("Brazo_MovVertical")] public Transform brazoVertical;
        [Tooltip("VacuumGripper")] public Transform ventosa;
        [Tooltip("PivotTurntable")] public Transform mesa;
        [Tooltip("PlataformaTurntable, hija de la mesa: el plato donde va la pieza")] public Transform platoMesa;
        [Tooltip("PusherTurntable")] public Transform expulsor;
        [Tooltip("Pivot_TornoFresa")] public Transform fresa;

        [Header("Aspecto de las piezas (igual que en SLD_Planta)")]
        public Mesh mallaPieza;
        public Material materialPieza;
        public float escalaMallaPieza = 100f;

        [Header("Ejes y cilindros")]
        public EjeVirtual ejeBandeja = new EjeVirtual("bandeja");
        public EjeVirtual ejeBrazo = new EjeVirtual("brazo");
        public EjeVirtual ejeMesa = new EjeVirtual("mesa");
        public CilindroVirtual cilPuerta = new CilindroVirtual();
        public CilindroVirtual cilBrazo = new CilindroVirtual();
        public CilindroVirtual cilExpulsor = new CilindroVirtual();
        [SoloLectura, Tooltip("El compresor lleva encendido al menos tiempoPresion")] public bool hayAire;

        [Header("Barreras de luz")]
        public BarreraLuzVirtual I5horno = new BarreraLuzVirtual("I5 entrada del horno (TXT 3)");
        public BarreraLuzVirtual I4cinta = new BarreraLuzVirtual("I4 final de la cinta (TXT 4)");

        [Header("Diagnóstico")]
        [SoloLectura] public int piezasEnEscena;
        [SoloLectura, Tooltip("Tiempo simulado de la planta, s")] public double tiempoPlanta_s;
        [SoloLectura, Tooltip("Frames que duraron más de 20 ms y se simularon como 20 ms")] public int framesRecortados;
        public RegistroPlanta registro = new RegistroPlanta();

        private readonly List<Pieza> _piezas = new List<Pieza>();
        private Transform _contenedor;
        private int _contadorPiezas;
        private float _tiempoCompresor;
        private Pieza _enVentosa;
        private bool _golpeEntregado;     // el expulsor ya ha soltado la pieza en esta carrera

        // Posiciones de reposo, leídas de la escena al empezar (bandeja fuera, brazo sobre la mesa, mesa frente al brazo).
        private Vector3 _bandeja0, _puerta0, _brazoH0, _brazoV0, _expulsor0;
        private Vector3 _dirBandeja, _dirBrazo;

        public IReadOnlyList<Pieza> Piezas => _piezas;

        void Start()
        {
            var necesarios = new Object[] { parametros, ioHorno, ioMesa, cinta, bandeja, platoBandeja, puerta, luzHorno,
                                            brazoHorizontal, brazoVertical, ventosa, mesa, platoMesa, expulsor, fresa };
            foreach (var o in necesarios)
                if (o == null)
                {
                    Debug.LogError("[MPO_Planta] Faltan referencias en el Inspector.");
                    enabled = false;
                    return;
                }

            var p = parametros;
            mesa.localRotation = Quaternion.identity;
            _bandeja0 = bandeja.position;
            _puerta0 = puerta.position;
            _brazoH0 = brazoHorizontal.position;
            _brazoV0 = brazoVertical.localPosition;
            _expulsor0 = expulsor.localPosition;
            // El horno está hacia −z desde la bandeja, y hacia +x desde la mesa (en el mundo).
            _dirBandeja = Vector3.back;
            _dirBrazo = Vector3.right;

            ejeBandeja.Configurar(p.vMaxBandeja, -p.sobrecarrera, p.carreraBandeja + p.sobrecarrera, 0f);
            ejeBrazo.Configurar(p.vMaxBrazo, -p.sobrecarrera, p.carreraBrazo + p.sobrecarrera, 0f);
            ejeMesa.Configurar(p.vMaxMesa, -p.sobrecarreraMesa, p.anguloCinta + p.sobrecarreraMesa, 0f);
            cinta.Configurar(p.longitudCinta, p.anchoCinta, p.vMaxCinta, 0.0);

            _contenedor = new GameObject("PiezasMPO").transform;
            _contenedor.SetParent(transform, false);

            float m = p.medioHaz;
            I4cinta.Colocar(cinta.PuntoMundo(p.posI4, -m, p.alturaHaz), cinta.PuntoMundo(p.posI4, m, p.alturaHaz));
            Vector3 centro = Apoyo(platoBandeja) + Vector3.up * (p.alturaHaz * 0.001f);
            Vector3 lado = Vector3.right * (m * 0.001f);
            I5horno.Colocar(centro - lado, centro + lado);

            Dibujar();
        }

        void Update()
        {
            LeerTeclas();

            SalidasTXT3 h = ioHorno.Salidas;
            SalidasTXT4 g = ioMesa.Salidas;
            if (Time.deltaTime > AvanceMaximoPorFrame_s) framesRecortados++;
            float dt = Mathf.Min(Time.deltaTime, AvanceMaximoPorFrame_s);
            int pasos = Mathf.Max(1, Mathf.CeilToInt(dt / PasoMaximo_s));
            for (int i = 0; i < pasos; i++) Paso(dt / pasos, h, g);

            luzHorno.enabled = h.O8 > 0;
            _piezas.RemoveAll(p => p == null);
            piezasEnEscena = _piezas.Count;
            MedirSensores();
            registro.Muestrear(tiempoPlanta_s, Firma());
        }

        // ── Un paso de simulación ─────────────────────────────────────────────

        private void Paso(float dt, SalidasTXT3 h, SalidasTXT4 g)
        {
            var p = parametros;
            tiempoPlanta_s += dt;

            // 1. Aire: un solo compresor (TXT 4) para los dos controladores.
            _tiempoCompresor = g.O8 ? _tiempoCompresor + dt : 0f;
            hayAire = g.O8 && _tiempoCompresor >= p.tiempoPresion;

            // 2. Ejes y cilindros.
            if (ejeBandeja.Avanzar(dt, h.M1)) EventoParada(ejeBandeja, "mm");
            if (ejeBrazo.Avanzar(dt, h.M2)) EventoParada(ejeBrazo, "mm");
            if (ejeMesa.Avanzar(dt, g.M1)) EventoParada(ejeMesa, "°");
            cilPuerta.Avanzar(dt, h.O7, hayAire, p.tiempoPuerta, p.tiempoPuerta);
            cilBrazo.Avanzar(dt, h.O6, hayAire, p.tiempoBajadaBrazo, p.tiempoBajadaBrazo);
            float antes = cilExpulsor.extension;
            cilExpulsor.Avanzar(dt, g.O7, hayAire, p.tiempoExpulsor, p.tiempoRetornoExpulsor);
            fresa.Rotate(Vector3.up, g.M2.Fraccion * p.velocidadFresa * dt, Space.Self);
            Dibujar();

            // 3. Traspasos de la pieza.
            Ventosa(h.O5 && hayAire);
            Expulsar(cilExpulsor.extension - antes);
            Deslizar(dt);

            // 4. Cinta de salida, y la pieza que llega al borde pasa a la SLD.
            cinta.Avanzar(dt, g.M3.speed, g.M3.dir, g.M3.running, _piezas, p.RadioPieza);
            PasarALaSLD();
            foreach (var pieza in _piezas) ColocarEnMundo(pieza);
        }

        /// <summary>Lleva los objetos de la escena a la posición de sus ejes y cilindros.</summary>
        private void Dibujar()
        {
            var p = parametros;
            bandeja.position = _bandeja0 + _dirBandeja * (ejeBandeja.posicion * 0.001f);
            brazoHorizontal.position = _brazoH0 + _dirBrazo * (ejeBrazo.posicion * 0.001f);
            mesa.localRotation = Quaternion.Euler(0f, ejeMesa.posicion, 0f);
            puerta.position = _puerta0 + Vector3.up * (cilPuerta.extension * p.carreraPuerta * 0.001f);
            // Las mallas de Adrián están a escala 100: 1 mm en el mundo = 0,00001 en local.
            brazoVertical.localPosition = _brazoV0 + Vector3.right * (cilBrazo.extension * p.bajadaBrazo * 0.00001f);
            expulsor.localPosition = _expulsor0 + Vector3.left * (cilExpulsor.extension * p.carreraExpulsor * 0.00001f);
        }

        // ── Traspasos ─────────────────────────────────────────────────────────

        private void Ventosa(bool vacio)
        {
            if (_enVentosa == null)
            {
                if (!vacio || cilBrazo.extension < 0.98f) return;
                foreach (var pieza in _piezas)
                {
                    if (pieza == null || (pieza.estado != EstadoPieza.EnBandeja && pieza.estado != EstadoPieza.EnMesa)) continue;
                    if (DistanciaEnPlanta(Centro(pieza), CentroVentosa()) > parametros.toleranciaAgarre) continue;
                    Evento($"{pieza.name}: la ventosa la coge ({pieza.estado})");
                    Vector3 centro = Centro(pieza);
                    pieza.CambiarEstado(EstadoPieza.EnVentosa);
                    Pegar(pieza, ventosa, centro);
                    _enVentosa = pieza;
                    return;
                }
                return;
            }
            if (vacio) return;

            // Sin vacío: la pieza cae sobre lo que tenga debajo.
            Pieza suelta = _enVentosa;
            _enVentosa = null;
            Vector3 c = Centro(suelta);
            if (DistanciaEnPlanta(c, Apoyo(platoMesa)) <= parametros.toleranciaApoyo) Apoyar(suelta, platoMesa, EstadoPieza.EnMesa, c);
            else if (DistanciaEnPlanta(c, Apoyo(platoBandeja)) <= parametros.toleranciaApoyo) Apoyar(suelta, platoBandeja, EstadoPieza.EnBandeja, c);
            else Caer(suelta, "la ventosa la suelta sin nada debajo");
        }

        private void Expulsar(float avance)
        {
            if (cilExpulsor.extension <= 0f) _golpeEntregado = false;
            if (avance <= 0f || _golpeEntregado) return;
            Vector3 empuje = expulsor.parent.TransformVector(Vector3.left * (avance * parametros.carreraExpulsor * 0.00001f));
            foreach (var pieza in _piezas)
            {
                if (pieza == null || pieza.estado != EstadoPieza.EnMesa) continue;
                Pegar(pieza, platoMesa, Centro(pieza) + empuje);
                if (cilExpulsor.extension < 1f) return;     // aún la está empujando
                _golpeEntregado = true;
                if (Mathf.Abs(ejeMesa.posicion - parametros.anguloCinta) > parametros.toleranciaExpulsion)
                {
                    Caer(pieza, $"expulsada con la mesa a {ejeMesa.posicion:F1}°, lejos de la cinta");
                    return;
                }
                Vector3 centro = Centro(pieza);
                pieza.CambiarEstado(EstadoPieza.Deslizando);
                pieza.portador = null;
                APuntoDeCinta(pieza, centro);
                Evento($"{pieza.name}: expulsada hacia la cinta de salida");
                return;
            }
        }

        /// <summary>Tras el golpe, la pieza se desliza de la mesa al eje de la cinta y baja a su altura.</summary>
        private void Deslizar(float dt)
        {
            foreach (var pieza in _piezas)
            {
                if (pieza == null || pieza.estado != EstadoPieza.Deslizando) continue;
                float altura = parametros.alturaPieza * 0.5f;
                var v = Vector2.MoveTowards(new Vector2(pieza.lateral_mm, pieza.altura_mm), new Vector2(0f, altura),
                                            parametros.velocidadDeslizamiento * dt);
                pieza.lateral_mm = v.x;
                pieza.altura_mm = v.y;
                if (v.x != 0f || v.y != altura) continue;
                pieza.CambiarEstado(EstadoPieza.EnCinta);
                Evento($"{pieza.name}: en la cinta de salida, a {pieza.posicion_mm:F1} mm");
            }
        }

        private void PasarALaSLD()
        {
            if (sld == null || cinta.velocidad_mm_s <= 0f) return;
            for (int i = _piezas.Count - 1; i >= 0; i--)
            {
                Pieza pieza = _piezas[i];
                if (pieza == null || pieza.estado != EstadoPieza.EnCinta || pieza.posicion_mm < parametros.longitudCinta) continue;
                if (!sld.RecibirPieza(pieza)) continue;     // sitio ocupado: espera en el borde
                _piezas.RemoveAt(i);
                Evento($"{pieza.name}: entregada a la SLD");
            }
        }

        private void Apoyar(Pieza pieza, Transform plato, EstadoPieza estado, Vector3 centro)
        {
            centro.y = Apoyo(plato).y + parametros.alturaPieza * 0.0005f;
            pieza.CambiarEstado(estado);
            Pegar(pieza, plato, centro);
            Evento($"{pieza.name}: la ventosa la deja ({estado}), a {DistanciaEnPlanta(centro, Apoyo(plato)):F1} mm del centro del plato");
        }

        private void Caer(Pieza pieza, string motivo)
        {
            Vector3 centro = Centro(pieza);
            centro.y = cinta.alturaSuperficie;               // a la altura de las cintas: solo para que se vea caída
            pieza.CambiarEstado(EstadoPieza.Caida);
            pieza.portador = null;
            pieza.ColocarCentro(centro);
            Evento($"{pieza.name}: CAÍDA, {motivo}");
            Debug.LogWarning($"[MPO_Planta] {pieza.name} se ha caído: {motivo}.");
        }

        // ── Geometría ─────────────────────────────────────────────────────────

        private static void Pegar(Pieza pieza, Transform portador, Vector3 centro)
        {
            pieza.portador = portador;
            pieza.centroEnPortador = portador.InverseTransformPoint(centro);
        }

        private Vector3 Centro(Pieza pieza) => pieza.portador != null
            ? pieza.portador.TransformPoint(pieza.centroEnPortador)
            : cinta.PuntoMundo(pieza.posicion_mm, pieza.lateral_mm, pieza.altura_mm);

        private void ColocarEnMundo(Pieza pieza)
        {
            if (pieza != null && pieza.estado != EstadoPieza.Caida) pieza.ColocarCentro(Centro(pieza));
        }

        /// <summary>Pasa un punto del mundo a coordenadas de la cinta (mm a lo largo, a un lado y en altura).</summary>
        private void APuntoDeCinta(Pieza pieza, Vector3 centro)
        {
            Vector3 d = (centro - cinta.PuntoMundo(0f, 0f, 0f)) * 1000f;
            pieza.posicion_mm = Mathf.Clamp(Vector3.Dot(d, cinta.eje), 0f, parametros.longitudCinta);
            pieza.lateral_mm = Vector3.Dot(d, cinta.Lateral);
            pieza.altura_mm = d.y;
        }

        /// <summary>Centro de la cara de arriba de un plato (bandeja o mesa).</summary>
        private static Vector3 Apoyo(Transform plato)
        {
            Bounds b = plato.GetComponent<Renderer>().bounds;
            return new Vector3(b.center.x, b.max.y, b.center.z);
        }

        private Vector3 CentroVentosa() => ventosa.GetComponent<Renderer>().bounds.center;

        private static float DistanciaEnPlanta(Vector3 a, Vector3 b) =>
            new Vector2(a.x - b.x, a.z - b.z).magnitude * 1000f;

        // ── Sensores ──────────────────────────────────────────────────────────

        private void MedirSensores()
        {
            Physics.SyncTransforms(); // los Transform se han movido a mano en este frame
            var p = parametros;
            const float eps = 0.01f;
            // Un final de carrera del extremo queda pulsado desde su posición hasta el tope.
            ioHorno.EscribirEntradas(
                i1: ejeBandeja.posicion >= p.carreraBandeja - eps,
                i2: ejeBandeja.posicion <= eps,
                i3: ejeBrazo.posicion >= p.carreraBrazo - eps,
                i5: I5horno.Medir());
            ioMesa.EscribirEntradas(
                i1: ejeMesa.posicion <= eps,
                i2: Mathf.Abs(ejeMesa.posicion - p.anguloFresa) <= p.zonaFinalFresa,
                i3: ejeMesa.posicion >= p.anguloCinta - eps,
                i4: I4cinta.Medir(),
                i5: ejeBrazo.posicion <= eps);
        }

        void OnDrawGizmos()
        {
            if (!Application.isPlaying) return;
            I5horno.DibujarGizmo();
            I4cinta.DibujarGizmo();
        }

        // ── Registro ──────────────────────────────────────────────────────────

        public const string CabeceraRegistro =
            "t_s;tipo;3I1;3I2;3I3;3I5;4I1;4I2;4I3;4I4;4I5;3M1;3M2;3O5;3O6;3O7;3O8;4M1;4M2;4M3;4O7;4O8;seguro3;seguro4;detalle";

        private string Firma()
        {
            string B(bool b) => RegistroPlanta.B(b);
            string M(SalidaMotor m) => m.running ? (m.dir == "CCW" ? "-" : "") + m.speed : "0";
            EntradasTXT3 a = ioHorno.entradas; EntradasTXT4 b4 = ioMesa.entradas;
            SalidasTXT3 h = ioHorno.Salidas; SalidasTXT4 g = ioMesa.Salidas;
            return $"{B(a.I1)};{B(a.I2)};{B(a.I3)};{B(a.I5)};{B(b4.I1)};{B(b4.I2)};{B(b4.I3)};{B(b4.I4)};{B(b4.I5)};" +
                   $"{M(h.M1)};{M(h.M2)};{B(h.O5)};{B(h.O6)};{B(h.O7)};{h.O8};" +
                   $"{M(g.M1)};{M(g.M2)};{M(g.M3)};{B(g.O7)};{B(g.O8)};{B(ioHorno.estadoSeguro)};{B(ioMesa.estadoSeguro)}";
        }

        private void Evento(string detalle) => registro.Evento(tiempoPlanta_s, Firma(), detalle);

        /// <summary>Dónde queda el eje al parar el motor: sirve para el punto 3 de D006.9 (cuánto se pasa).</summary>
        private void EventoParada(EjeVirtual eje, string unidad) => Evento($"{eje.nombre} parada en {eje.posicion:F2} {unidad}");

        /// <summary>Vuelca el registro a un CSV. Sin ruta: en la carpeta de datos de la aplicación.</summary>
        public string VolcarRegistro(string ruta = null)
        {
            if (string.IsNullOrEmpty(ruta))
                ruta = System.IO.Path.Combine(Application.persistentDataPath, "PlantaVirtual",
                                              $"registro_mpo_{System.DateTime.Now:yyyyMMdd_HHmmss}.csv");
            return registro.Volcar(ruta, CabeceraRegistro);
        }

        // ── Piezas ────────────────────────────────────────────────────────────

        /// <summary>Pone una pieza en la bandeja, como la deja el VGR. false si está dentro del horno u ocupada.</summary>
        public bool ColocarPieza(ColorPieza color)
        {
            if (!Application.isPlaying || _contenedor == null) return false;
            if (ejeBandeja.posicion > 1f || ejeBandeja.enMarcha)
            {
                Debug.LogWarning("[MPO_Planta] La bandeja no está fuera del horno.");
                return false;
            }
            foreach (var otra in _piezas)
                if (otra != null && otra.estado == EstadoPieza.EnBandeja)
                {
                    Debug.LogWarning("[MPO_Planta] Ya hay una pieza en la bandeja.");
                    return false;
                }

            var go = new GameObject($"Pieza{color}_MPO{++_contadorPiezas}");
            go.transform.SetParent(_contenedor, true);
            go.transform.localScale = Vector3.one * escalaMallaPieza;
            go.AddComponent<MeshFilter>().sharedMesh = mallaPieza;
            go.AddComponent<MeshRenderer>();
            go.AddComponent<BoxCollider>(); // se ajusta a la malla; lo usan los raycasts de las barreras

            var pieza = go.AddComponent<Pieza>();
            pieza.Inicializar(color, materialPieza);
            pieza.EmpezarEn(EstadoPieza.EnBandeja);
            Pegar(pieza, platoBandeja, Apoyo(platoBandeja) + Vector3.up * (parametros.alturaPieza * 0.0005f));
            _piezas.Add(pieza);
            ColocarEnMundo(pieza);
            Evento($"colocada {go.name} en la bandeja");
            return true;
        }

        /// <summary>El VGR deja una pieza en la bandeja. false si está dentro del horno, ocupada o lejos.</summary>
        public bool RecibirPieza(Pieza pieza, System.Predicate<Vector3> cerca)
        {
            if (!enabled || _contenedor == null || !cerca(Apoyo(platoBandeja))) return false;
            if (ejeBandeja.posicion > 1f || ejeBandeja.enMarcha || _piezas.Exists(p => p != null && p.estado == EstadoPieza.EnBandeja)) return false;
            if (!pieza.CambiarEstado(EstadoPieza.EnBandeja)) return false;
            pieza.transform.SetParent(_contenedor, true);
            // La bandeja tiene bordes: la pieza queda centrada, como al ponerla a mano.
            Pegar(pieza, platoBandeja, Apoyo(platoBandeja) + Vector3.up * (parametros.alturaPieza * 0.0005f));
            _piezas.Add(pieza);
            ColocarEnMundo(pieza);
            Evento($"{pieza.name}: el VGR la deja en la bandeja");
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
            if (k.digit4Key.wasPressedThisFrame) ColocarPieza(ColorPieza.Blanca);
            if (k.digit5Key.wasPressedThisFrame) ColocarPieza(ColorPieza.Roja);
            if (k.digit6Key.wasPressedThisFrame) ColocarPieza(ColorPieza.Azul);
            if (k.digit0Key.wasPressedThisFrame) QuitarTodas();
        }
    }
}
