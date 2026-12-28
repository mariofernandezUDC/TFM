// Pieza.cs · Una pieza de la planta virtual, con su color real (F0.6, D007).
//
// El color se fija UNA vez, al crearla, y nadie lo puede cambiar después:
// en la planta virtual la pieza no se "pinta" desde fuera, como hacían las
// marionetas. Es el dato que la planta conoce y SLD.py no.
//
// La pieza es una pequeña máquina de estados. No se mueve sola: la mueven la
// cinta, los cilindros y las rampas, que cambian su estado y su posición.
//
//   EnCinta ──(la empuja un cilindro)──▶ Empujada ──(cae en una rampa)──▶ EnRampa
//      Empujada retorna a EnCinta si el empuje termina antes de alcanzar el borde.
//      cualquier estado ──(Quitar todas)──▶ se destruye
//
// En el MPO (M3) hay estados propios, porque la pieza va pegada a lo que la lleva:
//   EnBandeja ⇄ EnVentosa ⇄ EnMesa ──(expulsor)──▶ Deslizando ──▶ EnCinta (la de salida, y después la SLD)
//      si algo la suelta donde no hay apoyo ──▶ Caida
//
// En el HBW la pieza va dentro de una caja (EnCaja) y no cambia de estado: se mueve la caja.
//
// El robot (VGR) la lleva de una estación a otra, siempre pasando por su ventosa:
//   EnEntrada, EnCaja, EnRampa, EnSalida ──▶ EnVentosa ──▶ EnCaja, EnBandeja, EnSalida, EnEntrada, EnCesta (no válida) o Caida

using UnityEngine;

namespace PlantaVirtual
{
    public enum ColorPieza { Blanca, Roja, Azul }

    public enum ResultadoCaptura { SinIntento, EnCurso, Capturada, NoCapturada }

    // Los valores nuevos van al final: Unity guarda los enum por su número.
    public enum EstadoPieza { EnCinta, Empujada, EnRampa, EnBandeja, EnVentosa, EnMesa, Deslizando, Caida, EnCaja, EnEntrada, EnSalida, EnCesta }

    [DisallowMultipleComponent]
    public class Pieza : MonoBehaviour
    {
        [SerializeField, SoloLectura] private ColorPieza colorReal;
        [SoloLectura] public EstadoPieza estado = EstadoPieza.EnCinta;

        [SoloLectura, Tooltip("Centro de la pieza a lo largo de la cinta, en mm desde su inicio")]
        public float posicion_mm;
        [SoloLectura, Tooltip("Centro de la pieza a un lado del eje de la cinta, en mm (+ = hacia las rampas)")]
        public float lateral_mm;
        [SoloLectura, Tooltip("Altura del centro de la pieza sobre la superficie de la cinta, en mm")]
        public float altura_mm;

        [SoloLectura, Tooltip("MPO: lo que lleva la pieza (bandeja, ventosa o mesa)")] public Transform portador;
        [SoloLectura, Tooltip("MPO: centro de la pieza en coordenadas del portador")] public Vector3 centroEnPortador;

        [SoloLectura] public ResultadoCaptura resultadoCaptura;
        [SoloLectura] public ColorPieza cilindroIntentado;
        [SoloLectura] public float descentrado_mm;

        private bool _inicializada;

        public ColorPieza ColorReal => colorReal;

        /// <summary>Número del chip NFC. 14 cifras, como los de verdad: con 8, VGR.py la tomaría por la tarjeta que vacía el almacén.</summary>
        public string Uid { get; private set; }

        /// <summary>Fija el color real y el aspecto. Solo se puede llamar una vez.</summary>
        public void Inicializar(ColorPieza color, Material materialBase)
        {
            if (_inicializada)
            {
                Debug.LogError($"[Pieza] {name}: el color real no se puede cambiar (D007).");
                return;
            }
            _inicializada = true;
            colorReal = color;
            Uid = "04" + System.Guid.NewGuid().ToString("N").Substring(0, 12);

            var renderer = GetComponent<MeshRenderer>();
            if (renderer != null && materialBase != null)
            {
                var m = new Material(materialBase) { name = $"Pieza{color}" };
                Color c = ColorVisible(color);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); // URP
                if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                renderer.material = m;
            }
        }

        /// <summary>Estado con el que nace la pieza (EnCinta en la SLD, EnBandeja en el MPO). Solo antes de moverla.</summary>
        public void EmpezarEn(EstadoPieza inicial) => estado = inicial;

        /// <summary>Coloca el centro de la malla en un punto del mundo (la malla no tiene el origen en su centro).</summary>
        public void ColocarCentro(Vector3 centro)
        {
            var filtro = GetComponent<MeshFilter>();
            transform.rotation = Quaternion.identity;
            Vector3 desfase = filtro != null && filtro.sharedMesh != null
                ? transform.TransformVector(filtro.sharedMesh.bounds.center) : Vector3.zero;
            transform.position = centro - desfase;
        }

        /// <summary>Cambia de estado. Solo se permiten los pasos del diagrama de arriba.</summary>
        public bool CambiarEstado(EstadoPieza nuevo)
        {
            bool permitido = estado switch
            {
                EstadoPieza.EnCinta => nuevo == EstadoPieza.Empujada,
                EstadoPieza.Empujada => nuevo == EstadoPieza.EnRampa || nuevo == EstadoPieza.EnCinta,
                EstadoPieza.EnBandeja => nuevo == EstadoPieza.EnVentosa,
                EstadoPieza.EnVentosa => nuevo == EstadoPieza.EnMesa || nuevo == EstadoPieza.EnBandeja || nuevo == EstadoPieza.Caida ||
                                         nuevo == EstadoPieza.EnCaja || nuevo == EstadoPieza.EnSalida || nuevo == EstadoPieza.EnEntrada ||
                                         nuevo == EstadoPieza.EnCesta,
                EstadoPieza.EnEntrada or EstadoPieza.EnSalida or EstadoPieza.EnCaja or EstadoPieza.EnRampa => nuevo == EstadoPieza.EnVentosa,
                EstadoPieza.EnMesa => nuevo == EstadoPieza.EnVentosa || nuevo == EstadoPieza.Deslizando || nuevo == EstadoPieza.Caida,
                EstadoPieza.Deslizando => nuevo == EstadoPieza.EnCinta,
                _ => false,
            };
            if (!permitido)
            {
                Debug.LogWarning($"[Pieza] {name}: paso no permitido {estado} → {nuevo}.");
                return false;
            }
            estado = nuevo;
            return true;
        }

        public static Color ColorVisible(ColorPieza c) => c switch
        {
            ColorPieza.Blanca => new Color(0.95f, 0.95f, 0.95f),
            ColorPieza.Roja => new Color(0.85f, 0.10f, 0.10f),
            _ => new Color(0.10f, 0.30f, 0.90f),
        };

        void OnDestroy()
        {
            var r = GetComponent<MeshRenderer>();
            if (r != null && _inicializada) Destroy(r.material);
        }
    }
}
