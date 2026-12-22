// ParametrosMPO.cs · Todos los valores mecánicos del MPO virtual, en un solo sitio (M3).
//
// Misma idea que ParametrosSLD: cada valor lleva su unidad, si es provisional y de dónde sale.
// TODO es provisional hasta la sesión de maqueta (M7). Orígenes:
//   - "Grabación real": tiempos de los tres ciclos reales de Unity/Assets/DatosSimulacion/
//     datosPieza{Blanca,Roja,Azul}.json (dt/mpo/*, 2026-07-29). Cada tiempo tiene ± 0,2 s.
//   - "Escena": geometría de PlantaVirtual.unity.
//   - "Suposición": sin dato; se elige un valor razonable.

using UnityEngine;

namespace PlantaVirtual
{
    [CreateAssetMenu(fileName = "ParametrosMPO", menuName = "Planta virtual/Parámetros MPO")]
    public class ParametrosMPO : ScriptableObject
    {
        [Header("Bandeja del horno (TXT 3, M1) · 0 = fuera")]
        public Parametro vMaxBandeja = new Parametro(19.9f, "mm/s",
            "Grabación real: 52,4 mm en 2,81/2,61/2,71 s (entrar) y 2,63/2,49/2,60 s (salir). Media 2,64 s.");
        public Parametro carreraBandeja = new Parametro(52.4f, "mm",
            "Escena: de posPlataformaFuera a posPlataformaDentro (ControladorHorno_mqtt), sobre el eje z.");

        [Header("Brazo (TXT 3, M2) · 0 = sobre la mesa")]
        public Parametro vMaxBrazo = new Parametro(20.4f, "mm/s",
            "Grabación real: 197 mm en 9,61/9,98/9,87 s (hacia el horno) y 9,42/9,59/9,40 s (hacia la mesa). Media 9,64 s.");
        public Parametro carreraBrazo = new Parametro(197f, "mm",
            "Escena: de zTurntable a zHorno (ControladorBrazoMPO), × 100.");
        public Parametro bajadaBrazo = new Parametro(26.8f, "mm",
            "Escena: de xReposo a xPickup (ControladorBrazoMPO), × 100. La ventosa queda justo sobre la pieza.");

        [Header("Mesa giratoria (TXT 4, M1) · 0 = frente al brazo, + = CW")]
        public Parametro vMaxMesa = new Parametro(113f, "°/s",
            "Grabación real: brazo → fresa en 1,73/1,50/1,52 s y fresa → cinta en 0,61/0,78/0,85 s.");
        public Parametro anguloFresa = new Parametro(176.85f, "°", "Escena: TurntableSierra (ControladorTurntableMPO_mqtt).");
        public Parametro anguloCinta = new Parametro(267.18f, "°", "Escena: TurntableCinta (ControladorTurntableMPO_mqtt).");
        public Parametro zonaFinalFresa = new Parametro(4f, "°",
            "Suposición: I2 está cerrado a ± este ángulo de la fresa. La mesa pasa de largo si nadie la para.");

        [Header("Topes mecánicos (D006.9, punto 3, sin medir)")]
        public Parametro sobrecarrera = new Parametro(1f, "mm",
            "Suposición: lo que la bandeja y el brazo pueden pasarse tras tocar el final de carrera antes del tope.");
        public Parametro sobrecarreraMesa = new Parametro(2f, "°", "Suposición: lo mismo, para la mesa.");

        [Header("Neumática (compresor del TXT 4)")]
        public Parametro tiempoPresion = new Parametro(0.2f, "s",
            "Suposición, igual que en la SLD. Tiene que ser < 0,4 s, lo que espera eject() con el compresor encendido (MPO.py).");
        public Parametro tiempoPuerta = new Parametro(0.5f, "s", "Escena: duracionMovimientoPuerta, ajustada a ojo por Adrián.");
        public Parametro carreraPuerta = new Parametro(22.8f, "mm", "Escena: de posPuertaCerrada a posPuertaAbierta (eje y).");
        public Parametro tiempoBajadaBrazo = new Parametro(0.2f, "s",
            "Suposición. Tiene que ser < 0,4 s, lo que espera release() antes de soltar (MPO.py).");
        public Parametro tiempoExpulsor = new Parametro(0.05f, "s",
            "Suposición. Tiene que ser < 0,1 s, el pulso de la válvula en eject() (MPO.py).");
        public Parametro tiempoRetornoExpulsor = new Parametro(0.15f, "s", "Suposición: retorno por muelle, como en la SLD.");
        public Parametro carreraExpulsor = new Parametro(24.5f, "mm",
            "Escena: de posEjectRetraido a posEjectExtendido (ControladorTurntableMPO_mqtt), × 100.");
        public Parametro velocidadDeslizamiento = new Parametro(300f, "mm/s",
            "Suposición: tras el golpe del expulsor, la pieza se desliza a esta velocidad hasta el eje de la cinta (≈ 26 mm).");

        [Header("Traspasos de la pieza")]
        public Parametro toleranciaAgarre = new Parametro(10f, "mm",
            "Suposición: la ventosa agarra si su centro está a menos de esta distancia (en planta) del centro de la pieza.");
        public Parametro toleranciaApoyo = new Parametro(12.5f, "mm",
            "Suposición: al soltarla, la pieza se queda en la bandeja o en la mesa si cae a menos de esta distancia del centro del plato. Si no, se cae.");
        public Parametro toleranciaExpulsion = new Parametro(10f, "°",
            "Suposición: el expulsor solo deja la pieza en la cinta si la mesa está a menos de este ángulo de la cinta.");

        [Header("Cinta de salida (TXT 4, M3)")]
        public Parametro vMaxCinta = new Parametro(46.6f, "mm/s",
            "La misma que la cinta de la SLD (calibrada en V6). Coincide con la grabación real: de cinta ON a I4 en 1,05/1,43/1,09 s.");
        public Parametro longitudCinta = new Parametro(134.8f, "mm", "Escena: tamaño z de CintaTransportadora_EntradaSLD.");
        public Parametro anchoCinta = new Parametro(29.5f, "mm", "Escena: tamaño x de la misma malla.");
        public Parametro posI4 = new Parametro(105.6f, "mm", "Escena: centro de SensorSalidaCinta (z 2,2638), desde el inicio de la cinta.");

        [Header("Barreras de luz")]
        public Parametro alturaHaz = new Parametro(7.2f, "mm",
            "Altura de los haces de I4 e I5 sobre la superficie de apoyo. I4: escena. I5: suposición; en la escena el haz queda a 15,8 mm del plato y pasaría por encima de la pieza (12,5 mm).");
        public Parametro medioHaz = new Parametro(35f, "mm", "Suposición: distancia del centro a cada extremo del haz.");

        [Header("Pieza")]
        public Parametro diametroPieza = new Parametro(25f, "mm", "Escena: malla de PiezaBase.prefab, como en la SLD.");
        public Parametro alturaPieza = new Parametro(12.5f, "mm", "Escena: malla de PiezaBase.prefab, como en la SLD.");

        [Header("Fresa (solo se ve: no tiene sensor)")]
        public Parametro velocidadFresa = new Parametro(512f, "°/s", "Escena: VelocidadSierra, ajustada a ojo por Adrián.");

        public float RadioPieza => diametroPieza.valor * 0.5f;
    }
}
