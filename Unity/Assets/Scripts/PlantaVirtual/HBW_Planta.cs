// HBW_Planta.cs · La planta virtual del almacén: dos ejes con encoder, horquilla, cinta y 9 cajas (D007, D006.10).
//
// Igual que MPO_Planta: lee las salidas (TXT 1), mueve la planta con ellas, mide los sensores y
// escribe las entradas.
//
// Cómo coge y deja una caja (lo que hace HBW_AxesNRef.py):
//   coger: la horquilla entra POR DEBAJO de la caja, sube 40 pasos y se la lleva al recogerse;
//   dejar: entra con la caja en alto, baja 40 pasos y la caja se queda en su apoyo.
// Aquí cada apoyo (los 9 huecos y la cinta) tiene una altura. Con la horquilla extendida y alineada,
// si cruza esa altura subiendo coge la caja, y si la cruza bajando la deja. Todo cinemático.
//
// Quién pone y quita las piezas de la caja que espera fuera:
//   - VGR_Planta, si su programa está en marcha (--estacion vgr+hbw o fabrica). Mayús + 7, 8 y 9 piden
//     una pieza blanca, roja o azul; sin Mayús, VGR_Planta la deja en la entrada.
//   - Si no (--estacion hbw), un «VGR fingido»: las mismas teclas piden guardar o sacar, lo atiende
//     virtual/vgr_fingido.py, y la pieza aparece o desaparece sola.
//
// Mismo paso de simulación que la SLD: 5 ms como máximo, y 20 ms como máximo por frame.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PlantaVirtual
{
    public enum EstadoCaja { EnHueco, EnHorquilla, EnCinta }

    /// <summary>Una caja del almacén. No se mueve sola: la mueven la horquilla y la cinta.</summary>
    [System.Serializable]
    public class CajaVirtual
    {
        public string nombre;
        public Transform objeto;
        [SoloLectura] public EstadoCaja estado;
        [SoloLectura, Tooltip("Hueco en el que está, de 0 a 8 (columna × 3 + fila). -1 = en ninguno")] public int hueco = -1;
        [SoloLectura, Tooltip("En la cinta: centro de la caja, en mm desde el extremo de dentro")] public float posicion_mm;
        [SoloLectura] public Pieza pieza;
        [System.NonSerialized] public Vector3 desfase;      // del pivote al centro de la malla, en el mundo
        [System.NonSerialized] public Vector3 enHorquilla;  // del centro de la horquilla al de la caja
    }

    [DefaultExecutionOrder(-50)] // antes que los PuenteVio, que hacen la foto de las entradas en su Update
    public class HBW_Planta : MonoBehaviour
    {
        private const float PasoMaximo_s = 0.005f;
        private const float AvanceMaximoPorFrame_s = 0.020f;
        public const string TopicPedidos = "vio/hbw/pedido";

        [Header("Referencias")]
        public ParametrosHBW parametros;
        public VirtualIO_TXT1 io;
        [Tooltip("El robot. Con su programa en marcha, sustituye al VGR fingido")] public VGR_Planta vgr;
        [Tooltip("Cinta de entrada y salida. Su inicio es el extremo de dentro (I4) y CW lleva hacia fuera (I1)")] public CintaVirtual cinta;

        [Header("Objetos de la escena (guardados con los tres ejes en 0)")]
        [Tooltip("El carro que va de lado a lado")] public Transform ejeHorizontal;
        [Tooltip("El carro que sube y baja")] public Transform ejeVertical;
        [Tooltip("La horquilla que se extiende")] public Transform horquilla;
        [Tooltip("Hacia dónde se aleja cada eje de su 0, en el mundo")] public Vector3 dirHorizontal, dirVertical, dirHorquilla;
        [Tooltip("Las 9 cajas, por columna y fila: 1-1, 1-2, 1-3, 2-1… (el orden de num2xy en HBW_Storage.py)")] public Transform[] objetosCaja;

        [Header("Aspecto de las piezas (igual que en SLD_Planta)")]
        public Mesh mallaPieza;
        public Material materialPieza;
        public float escalaMallaPieza = 100f;

        [Header("Ejes")]
        public EjeEncoder ejeX = new EjeEncoder("horizontal");
        public EjeEncoder ejeY = new EjeEncoder("vertical");
        public EjeVirtual ejeHorquilla = new EjeVirtual("horquilla");

        [Header("VGR fingido")]
        [Tooltip("Sin el programa del VGR, pone y quita la pieza cuando la caja espera fuera")] public bool vgrFingido = true;
        [SoloLectura] public int pedidosPendientes;

        [Header("Diagnóstico")]
        public List<CajaVirtual> cajas = new List<CajaVirtual>();
        [SoloLectura] public int choques;
        [SoloLectura, Tooltip("Tiempo simulado de la planta, s")] public double tiempoPlanta_s;
        [SoloLectura, Tooltip("Frames que duraron más de 20 ms y se simularon como 20 ms")] public int framesRecortados;
        public RegistroPlanta registro = new RegistroPlanta();

        private struct Pedido { public bool guardar; public ColorPieza color; }
        private readonly Queue<Pedido> _pedidos = new Queue<Pedido>();

        private CajaVirtual _llevada;
        private Vector3 _x0, _y0, _h0;                       // posiciones de reposo de los tres objetos (ejes en 0)
        private readonly Vector3[] _centroHueco = new Vector3[9];
        private Vector3 _tamCaja;                            // en el mundo, m
        private float _largoCaja_mm;                         // a lo largo de la cinta
        private float _cintaParada_s;
        private bool _chocando;
        private int _contadorPiezas;

        public CajaVirtual CajaEnHorquilla => _llevada;
        private bool HayVgr => vgr != null && vgr.Conectado;

        void Start()
        {
            bool falta = parametros == null || io == null || cinta == null || ejeHorizontal == null || ejeVertical == null ||
                         horquilla == null || objetosCaja == null || objetosCaja.Length != 9;
            for (int i = 0; !falta && i < 9; i++) falta = objetosCaja[i] == null;
            if (falta)
            {
                Debug.LogError("[HBW_Planta] Faltan referencias en el Inspector.");
                enabled = false;
                return;
            }

            var p = parametros;
            _x0 = ejeHorizontal.localPosition; _y0 = ejeVertical.localPosition; _h0 = horquilla.localPosition;
            ejeX.Configurar(p.vHorizontalCW, p.vHorizontalCCW, -p.sobrecarreraEjes, p.maxHorizontal, p.inicialHorizontal);
            ejeY.Configurar(p.vVerticalCW, p.vVerticalCCW, -p.sobrecarreraEjes, p.maxVertical, p.inicialVertical);
            ejeHorquilla.Configurar(p.vMaxHorquilla, -p.sobrecarreraHorquilla, p.carreraHorquilla + p.sobrecarreraHorquilla, 0f);
            cinta.Configurar(p.longitudCinta, p.anchoCinta, p.vMaxCinta, 0.0);

            cajas.Clear();
            for (int i = 0; i < 9; i++)
            {
                Transform t = objetosCaja[i];
                // Los proxies de Adrián reaccionan a los triggers aunque estén desactivados. Aquí manda la planta (D007).
                foreach (var rb in t.GetComponentsInChildren<Rigidbody>()) { rb.isKinematic = true; rb.detectCollisions = false; }
                Bounds b = MallaDe(t);
                _centroHueco[i] = b.center;
                _tamCaja = b.size;
                cajas.Add(new CajaVirtual { nombre = $"caja {i / 3 + 1}-{i % 3 + 1}", objeto = t, estado = EstadoCaja.EnHueco,
                                            hueco = i, desfase = b.center - t.position });
            }
            _largoCaja_mm = 1000f * (Mathf.Abs(cinta.eje.x) * _tamCaja.x + Mathf.Abs(cinta.eje.z) * _tamCaja.z);
            Dibujar();
        }

        void Update()
        {
            LeerTeclas();
            SalidasTXT1 s = io.Salidas;
            if (Time.deltaTime > AvanceMaximoPorFrame_s) framesRecortados++;
            float dt = Mathf.Min(Time.deltaTime, AvanceMaximoPorFrame_s);
            int pasos = Mathf.Max(1, Mathf.CeilToInt(dt / PasoMaximo_s));
            for (int i = 0; i < pasos; i++) Paso(dt / pasos, s);
            VgrFingido(dt);
            MedirSensores();
            registro.Muestrear(tiempoPlanta_s, Firma());
        }

        // ── Un paso de simulación ─────────────────────────────────────────────

        private static readonly List<Pieza> SinPiezas = new List<Pieza>();   // en esta cinta van cajas, no piezas sueltas

        private void Paso(float dt, SalidasTXT1 s)
        {
            tiempoPlanta_s += dt;
            float yAntes = (float)ejeY.posicion;
            if (ejeX.Avanzar(dt, s.M2)) Evento($"horizontal parado en {ejeX.posicion:F1} pasos");
            if (ejeY.Avanzar(dt, s.M4)) Evento($"vertical parado en {ejeY.posicion:F1} pasos");
            if (ejeHorquilla.Avanzar(dt, s.M3)) Evento($"horquilla parada en {ejeHorquilla.posicion:F2} mm");
            Dibujar();

            VigilarChoque();
            Traspasar(yAntes, (float)ejeY.posicion);

            cinta.Avanzar(dt, s.M1.speed, s.M1.dir, s.M1.running, SinPiezas, 0f);
            _cintaParada_s = cinta.velocidad_mm_s == 0f ? _cintaParada_s + dt : 0f;
            foreach (var c in cajas)
            {
                if (c.estado == EstadoCaja.EnCinta)
                    c.posicion_mm = Mathf.Clamp(c.posicion_mm + cinta.velocidad_mm_s * dt, 0f, parametros.longitudCinta);
                Colocar(c);
            }
        }

        /// <summary>Lleva los objetos de la escena a la posición de sus ejes.</summary>
        private void Dibujar()
        {
            var p = parametros;
            Mover(ejeHorizontal, _x0, dirHorizontal, (float)ejeX.posicion * p.mmPorPasoHorizontal);
            Mover(ejeVertical, _y0, dirVertical, (float)ejeY.posicion * p.mmPorPasoVertical + p.ajusteAltura);
            Mover(horquilla, _h0, dirHorquilla, ejeHorquilla.posicion);
        }

        private static void Mover(Transform t, Vector3 reposoLocal, Vector3 dirMundo, float mm)
        {
            Vector3 d = dirMundo.normalized * (mm * 0.001f);
            t.localPosition = reposoLocal + (t.parent != null ? t.parent.InverseTransformVector(d) : d);
        }

        // ── Coger y dejar cajas ───────────────────────────────────────────────

        private bool HorquillaFuera => ejeHorquilla.posicion >= parametros.carreraHorquilla - 1f;
        private float AlturaApoyoHueco(int hueco) => parametros.PasosFila(hueco % 3) - parametros.levantar * 0.5f;
        private float AlturaApoyoCinta => parametros.pasosCintaVertical - parametros.levantar * 0.5f;
        private bool Alineada(float pasosX) => Mathf.Abs((float)ejeX.posicion - pasosX) <= parametros.toleranciaAlineacion;

        private void Traspasar(float antes, float ahora)
        {
            if (!HorquillaFuera || antes == ahora) return;
            bool Sube(float h) => antes >= h && ahora < h;      // el eje vertical crece hacia abajo
            bool Baja(float h) => antes < h && ahora >= h;

            if (_llevada == null)
            {
                foreach (var c in cajas)
                {
                    bool coge = c.estado == EstadoCaja.EnHueco
                        ? Alineada(parametros.PasosColumna(c.hueco / 3)) && Sube(AlturaApoyoHueco(c.hueco))
                        : Alineada(parametros.pasosCintaHorizontal) && Sube(AlturaApoyoCinta) &&
                          Mathf.Abs(DistanciaALaHorquilla(c)) <= parametros.toleranciaAgarre;
                    if (!coge) continue;
                    Evento($"{c.nombre}: la horquilla la coge ({(c.estado == EstadoCaja.EnHueco ? NombreHueco(c.hueco) : $"cinta, a {c.posicion_mm:F1} mm")})");
                    c.enHorquilla = Centro(c) - CentroHorquilla();
                    c.estado = EstadoCaja.EnHorquilla;
                    c.hueco = -1;
                    _llevada = c;
                    return;
                }
                return;
            }

            CajaVirtual llevada = _llevada;
            for (int h = 0; h < 9; h++)
            {
                if (!Alineada(parametros.PasosColumna(h / 3)) || !Baja(AlturaApoyoHueco(h))) continue;
                if (cajas.Exists(c => c.hueco == h)) { Choque($"{llevada.nombre}: {NombreHueco(h)} ya está ocupado"); return; }
                Evento($"{llevada.nombre}: la deja en {NombreHueco(h)}, a {1000f * (Centro(llevada) - _centroHueco[h]).magnitude:F1} mm de su sitio");
                llevada.estado = EstadoCaja.EnHueco;       // el hueco tiene guías: la caja queda centrada
                llevada.hueco = h;
                _llevada = null;
                return;
            }
            if (Alineada(parametros.pasosCintaHorizontal) && Baja(AlturaApoyoCinta))
            {
                llevada.posicion_mm = Mathf.Clamp(EnCinta(Centro(llevada)), 0f, parametros.longitudCinta);
                llevada.estado = EstadoCaja.EnCinta;
                _llevada = null;
                Evento($"{llevada.nombre}: la deja en la cinta, a {llevada.posicion_mm:F1} mm");
            }
        }

        /// <summary>El carro no puede ir de un hueco a otro con la horquilla fuera. No se simula el golpe: se avisa.</summary>
        private void VigilarChoque()
        {
            bool mal = ejeX.enMarcha && ejeHorquilla.posicion > 2f;
            if (mal && !_chocando) Choque($"el carro se mueve de lado con la horquilla a {ejeHorquilla.posicion:F1} mm");
            _chocando = mal;
        }

        private void Choque(string que)
        {
            choques++;
            Evento("CHOQUE, " + que);
            Debug.LogWarning($"[HBW_Planta] Choque: {que}.");
        }

        // ── Geometría ─────────────────────────────────────────────────────────

        private static Bounds MallaDe(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private Vector3 CentroHorquilla() => horquilla.position;

        private Vector3 Centro(CajaVirtual c) => c.estado switch
        {
            EstadoCaja.EnHueco => _centroHueco[c.hueco],
            EstadoCaja.EnHorquilla => CentroHorquilla() + c.enHorquilla,
            _ => cinta.PuntoMundo(c.posicion_mm, 0f, _tamCaja.y * 500f),
        };

        private void Colocar(CajaVirtual c)
        {
            c.objeto.position = Centro(c) - c.desfase;
            if (c.pieza != null) c.pieza.ColocarCentro(CentroPieza(c));
        }

        /// <summary>La pieza va apoyada en el fondo de la caja.</summary>
        private Vector3 CentroPieza(CajaVirtual c) =>
            Centro(c) + Vector3.up * (-_tamCaja.y * 0.5f + (parametros.fondoCaja + parametros.alturaPieza * 0.5f) * 0.001f);

        /// <summary>mm a lo largo de la cinta de un punto del mundo.</summary>
        private float EnCinta(Vector3 punto) => 1000f * Vector3.Dot(punto - cinta.PuntoMundo(0f, 0f, 0f), cinta.eje);

        /// <summary>Distancia, a lo largo de la cinta, de una caja al sitio donde la horquilla la llevaría centrada.</summary>
        private float DistanciaALaHorquilla(CajaVirtual c) => c.posicion_mm - parametros.posHorquillaEnCinta;

        private static string NombreHueco(int h) => $"hueco {h / 3 + 1}-{h % 3 + 1}";

        // ── Sensores ──────────────────────────────────────────────────────────

        private void MedirSensores()
        {
            var p = parametros;
            const float eps = 0.01f;
            io.EscribirEntradas(
                i1: Tapa(p.posI1), i4: Tapa(p.posI4),
                i5: ejeX.posicion <= 0.0,
                i6: ejeHorquilla.posicion <= eps,
                i7: ejeHorquilla.posicion >= p.carreraHorquilla - eps,
                i8: ejeY.posicion <= 0.0,
                c2: ejeX.cuenta, c4: ejeY.cuenta);
        }

        /// <summary>true si alguna caja corta la barrera que está a s mm. También la corta una caja en la horquilla, si pasa por ahí.</summary>
        private bool Tapa(float s)
        {
            foreach (var c in cajas)
            {
                if (c.estado == EstadoCaja.EnHueco) continue;
                Vector3 d = Centro(c) - cinta.PuntoMundo(s, 0f, _tamCaja.y * 500f);
                if (Mathf.Abs(Vector3.Dot(d, cinta.eje)) * 1000f <= _largoCaja_mm * 0.5f &&
                    Mathf.Abs(Vector3.Dot(d, cinta.Lateral)) * 1000f <= parametros.anchoCinta * 0.5f &&
                    Mathf.Abs(d.y) <= _tamCaja.y * 0.5f) return true;
            }
            return false;
        }

        // ── VGR fingido ───────────────────────────────────────────────────────

        /// <summary>Pide guardar o sacar una pieza. false si no se puede (almacén lleno de ese color, o no hay ninguna).</summary>
        public bool Pedir(bool guardar, ColorPieza color)
        {
            if (!Application.isPlaying || !(HayVgr ? !guardar : vgrFingido)) return false;   // con el VGR, guardar es dejarla en la entrada
            if (io.estadoSeguro)
            {
                Debug.LogWarning("[HBW_Planta] No hay programa: lanza antes  py -3.12 virtual/run_virtual.py --estacion hbw");
                return false;
            }
            // Cuántas habrá de ese color cuando le toque a este pedido. La regla de 3 por color es de HBW_Storage.py.
            int n = cajas.FindAll(c => c.pieza != null && c.pieza.ColorReal == color).Count;
            foreach (var q in _pedidos) if (q.color == color) n += q.guardar ? 1 : -1;
            if (guardar ? n >= 3 : n <= 0)
            {
                Debug.LogWarning(guardar ? $"[HBW_Planta] Ya hay 3 piezas de color {color}." : $"[HBW_Planta] No hay ninguna pieza de color {color}.");
                return false;
            }
            string c3 = color == ColorPieza.Blanca ? "WHITE" : color == ColorPieza.Roja ? "RED" : "BLUE";
            if (!io.Publicar(TopicPedidos, $"{{\"accion\": \"{(guardar ? "guardar" : "sacar")}\", \"color\": \"{c3}\"}}")) return false;
            if (!HayVgr) _pedidos.Enqueue(new Pedido { guardar = guardar, color = color });
            Evento($"pedido: {(guardar ? "guardar" : "sacar")} {color}");
            return true;
        }

        private void VgrFingido(float dt)
        {
            if (io.estadoSeguro || HayVgr) _pedidos.Clear();       // sin programa nadie los va a atender
            pedidosPendientes = _pedidos.Count;
            if (!vgrFingido || _pedidos.Count == 0) return;
            Pedido q = _pedidos.Peek();
            if (_cintaParada_s < (q.guardar ? parametros.esperaDejar : parametros.esperaCoger)) return;
            CajaVirtual c = cajas.Find(x => x.estado == EstadoCaja.EnCinta && Mathf.Abs(x.posicion_mm - parametros.posI1) <= _largoCaja_mm * 0.5f);
            if (c == null) return;
            _pedidos.Dequeue();
            if (q.guardar)
            {
                if (c.pieza != null) { Choque($"{c.nombre}: tenía que salir vacía y trae una pieza"); return; }
                c.pieza = CrearPieza(q.color);
                Colocar(c);
                Evento($"{c.nombre}: el VGR fingido deja una pieza {q.color}");
                return;
            }
            if (c.pieza == null || c.pieza.ColorReal != q.color)
            {
                Choque($"{c.nombre}: tenía que salir una pieza {q.color} y trae {(c.pieza == null ? "nada" : c.pieza.ColorReal.ToString())}");
                return;
            }
            Evento($"{c.nombre}: el VGR fingido coge la pieza {q.color}");
            Destroy(c.pieza.gameObject);
            c.pieza = null;
        }

        // ── VGR virtual ───────────────────────────────────────────────────────

        /// <summary>El VGR coge la pieza de la caja que está en la cinta, si alcanza su centro. null si no hay.</summary>
        public Pieza DarPieza(System.Predicate<Vector3> alcanza)
        {
            CajaVirtual c = cajas.Find(x => x.estado == EstadoCaja.EnCinta && x.pieza != null && alcanza(CentroPieza(x)));
            if (c == null) return null;
            Pieza pieza = c.pieza;
            c.pieza = null;
            Evento($"{c.nombre}: el VGR se lleva la pieza {pieza.ColorReal}");
            return pieza;
        }

        /// <summary>El VGR deja una pieza en la caja vacía que está en la cinta. false si no hay ninguna cerca.</summary>
        public bool RecibirPieza(Pieza pieza, System.Predicate<Vector3> cerca)
        {
            CajaVirtual c = cajas.Find(x => x.estado == EstadoCaja.EnCinta && x.pieza == null && cerca(CentroPieza(x)));
            if (c == null || !pieza.CambiarEstado(EstadoPieza.EnCaja)) return false;
            pieza.transform.SetParent(transform, true);
            c.pieza = pieza;
            Colocar(c);
            Evento($"{c.nombre}: el VGR deja una pieza {pieza.ColorReal}");
            return true;
        }

        private Pieza CrearPieza(ColorPieza color)
        {
            var go = new GameObject($"Pieza{color}_HBW{++_contadorPiezas}");
            go.transform.SetParent(transform, true);
            go.transform.localScale = Vector3.one * escalaMallaPieza;
            go.AddComponent<MeshFilter>().sharedMesh = mallaPieza;
            go.AddComponent<MeshRenderer>();
            go.AddComponent<BoxCollider>(); // para las barreras de las demás estaciones, si se la lleva el VGR
            var pieza = go.AddComponent<Pieza>();
            pieza.Inicializar(color, materialPieza);
            pieza.EmpezarEn(EstadoPieza.EnCaja);
            return pieza;
        }

        private void LeerTeclas()
        {
            var k = Keyboard.current;
            if (k == null) return;
            bool guardar = !k.shiftKey.isPressed;
            if (k.digit7Key.wasPressedThisFrame) Pedir(guardar, ColorPieza.Blanca);
            if (k.digit8Key.wasPressedThisFrame) Pedir(guardar, ColorPieza.Roja);
            if (k.digit9Key.wasPressedThisFrame) Pedir(guardar, ColorPieza.Azul);
        }

        // ── Registro ──────────────────────────────────────────────────────────

        public const string CabeceraRegistro = "t_s;tipo;I1;I4;I5;I6;I7;I8;M1;M2;M3;M4;seguro;x_pasos;y_pasos;horquilla_mm;detalle";

        private string Firma()
        {
            string B(bool b) => RegistroPlanta.B(b);
            string M(SalidaMotor m) => m.running ? (m.dir == "CCW" ? "-" : "") + m.speed : "0";
            EntradasTXT1 e = io.entradas; SalidasTXT1 s = io.Salidas;
            // Con los ejes en marcha, una línea cada 25 pasos (o 5 mm): basta para dibujar el recorrido.
            return $"{B(e.I1)};{B(e.I4)};{B(e.I5)};{B(e.I6)};{B(e.I7)};{B(e.I8)};{M(s.M1)};{M(s.M2.motor)};{M(s.M3)};{M(s.M4.motor)};" +
                   $"{B(io.estadoSeguro)};{Mathf.Round((float)ejeX.posicion / 25f) * 25f};{Mathf.Round((float)ejeY.posicion / 25f) * 25f};" +
                   $"{Mathf.Round(ejeHorquilla.posicion / 5f) * 5f}";
        }

        private void Evento(string detalle) => registro.Evento(tiempoPlanta_s, Firma(), detalle);

        /// <summary>Vuelca el registro a un CSV. Sin ruta: en la carpeta de datos de la aplicación.</summary>
        public string VolcarRegistro(string ruta = null)
        {
            if (string.IsNullOrEmpty(ruta))
                ruta = System.IO.Path.Combine(Application.persistentDataPath, "PlantaVirtual",
                                              $"registro_hbw_{System.DateTime.Now:yyyyMMdd_HHmmss}.csv");
            return registro.Volcar(ruta, CabeceraRegistro);
        }
    }
}
