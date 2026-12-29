// ParametrosHBW.cs · Todos los valores mecánicos del almacén virtual, en un solo sitio.
//
// Misma idea que ParametrosSLD y ParametrosMPO: cada valor lleva su unidad, si es provisional y de
// dónde sale. TODO es provisional hasta medirlo en la maqueta. Orígenes:
//   - "Programa": HBW_AxesNRef.py, Axes1Ref.py. Son los pasos que usa la fábrica real.
//   - "Grabación real": Unity/Assets/DatosSimulacion/datosPieza{Blanca,Roja,Azul}.json
//     (dt/hbw/*, julio de 2026). Cada tiempo tiene ± 0,2 s.
//   - "Escena": geometría de PlantaVirtual.unity, ajustada por Adrián.
//   - "Suposición": sin dato; se elige un valor razonable.

using UnityEngine;

namespace PlantaVirtual
{
    [CreateAssetMenu(fileName = "ParametrosHBW", menuName = "Planta virtual/Parámetros HBW")]
    public class ParametrosHBW : ScriptableObject
    {
        [Header("mm por paso de encoder · LO PRIMERO QUE HAY QUE MEDIR EN LA MAQUETA")]
        public Parametro mmPorPasoHorizontal = new Parametro(0.1476f, "mm/paso",
            "Escena: 293,0 mm entre unityH_Min y unityH_Max (ControladorHBWposition_mqtt) / 1985 pasos. Las columnas dan casi lo mismo: 179,0 mm / 1215 pasos = 0,1473.");
        public Parametro mmPorPasoVertical = new Parametro(0.1454f, "mm/paso",
            "Escena: 122,9 mm entre unityV_Min y unityV_Max / 845 pasos. Las filas dan casi lo mismo: 113,5 mm / 775 pasos = 0,1465.");

        [Header("Eje horizontal (M2, C2, I5) · 0 = referencia, CW = se aleja")]
        public Parametro vHorizontalCW = new Parametro(167.2f, "pasos/s", "Grabación real, a 512.");
        public Parametro vHorizontalCCW = new Parametro(189.3f, "pasos/s", "Grabación real, a 512.");
        public Parametro maxHorizontal = new Parametro(2060f, "pasos", "Suposición: tope 10 pasos después del límite del programa (2050, Axes1Ref.py).");

        [Header("Eje vertical (M4, C4, I8) · 0 = arriba, CW = baja")]
        public Parametro vVerticalCW = new Parametro(190.6f, "pasos/s", "Grabación real, a 512, bajando.");
        public Parametro vVerticalCCW = new Parametro(156.2f, "pasos/s", "Grabación real, a 512, subiendo.");
        public Parametro maxVertical = new Parametro(860f, "pasos", "Suposición: tope 10 pasos después del límite del programa (850, Axes1Ref.py).");

        public Parametro ajusteAltura = new Parametro(5f, "mm",
            "Escena: lo que se baja la horquilla respecto al 0 de Adrián, para que toque la caja por debajo y no la atraviese. Solo se ve.");

        [Header("Los dos ejes")]
        public Parametro sobrecarreraEjes = new Parametro(20f, "pasos", "Suposición: lo que pueden pasarse del final de carrera antes del tope.");
        public Parametro inicialHorizontal = new Parametro(170f, "pasos", "Programa: donde aparca parkHBW() (HBW.py).");
        public Parametro inicialVertical = new Parametro(850f, "pasos", "Programa: donde aparca parkHBW() (HBW.py).");

        [Header("Horquilla (M3, I6, I7) · 0 = recogida, CW = se extiende")]
        public Parametro carreraHorquilla = new Parametro(39.3f, "mm", "Escena: de unityE_Recogido a unityE_Estirado.");
        public Parametro vMaxHorquilla = new Parametro(9.68f, "mm/s",
            "Grabación real: extenderse tarda 3,93 s de media y recogerse 4,19 s (12 veces cada uno). Se usa la media, 4,06 s.");
        public Parametro sobrecarreraHorquilla = new Parametro(1f, "mm", "Suposición.");

        [Header("Dónde están los apoyos, en pasos")]
        public Parametro columna1 = new Parametro(750f, "pasos", "Programa: poslist_HBW_defaults.");
        public Parametro columna2 = new Parametro(1360f, "pasos", "Programa: poslist_HBW_defaults.");
        public Parametro columna3 = new Parametro(1965f, "pasos", "Programa: poslist_HBW_defaults.");
        public Parametro fila1 = new Parametro(70f, "pasos", "Programa: poslist_HBW_defaults.");
        public Parametro fila2 = new Parametro(435f, "pasos", "Programa: poslist_HBW_defaults.");
        public Parametro fila3 = new Parametro(845f, "pasos", "Programa: poslist_HBW_defaults.");
        public Parametro pasosCintaHorizontal = new Parametro(0f, "pasos", "Programa: poslist_HBW_defaults (Belt).");
        public Parametro pasosCintaVertical = new Parametro(710f, "pasos", "Programa: poslist_HBW_defaults (Belt).");
        public Parametro levantar = new Parametro(40f, "pasos", "Programa: OFFSET_Y. La caja cambia de manos a mitad de esta subida o bajada.");
        public Parametro toleranciaAlineacion = new Parametro(20f, "pasos", "Suposición: descentrado de lado con el que la horquilla aún coge y deja la caja (≈ 3 mm).");
        public Parametro toleranciaAgarre = new Parametro(12f, "mm", "Suposición: en la cinta, lo lejos que puede estar la caja del centro de la horquilla para que la coja.");

        [Header("Cinta (M1) · 0 = extremo de dentro, CW = hacia fuera")]
        public Parametro longitudCinta = new Parametro(128.2f, "mm", "Escena: largo de las dos gomas (9V_Gummi_hochregal).");
        public Parametro anchoCinta = new Parametro(30f, "mm", "Escena: ancho de la caja, que es más ancha que las gomas.");
        public Parametro vMaxCinta = new Parametro(73f, "mm/s",
            "Grabación real: a 400, de soltar una barrera a tapar la otra pasan 1,31 s de media (6 veces). Son 105 mm entre barreras menos 30 de caja: 57 mm/s.");
        public Parametro posI4 = new Parametro(11.1f, "mm", "Escena: centro de SensorPiezaEntrada (x 1,6228).");
        public Parametro posI1 = new Parametro(116.1f, "mm", "Escena: centro de SensorPiezaSalida (x 1,5178).");
        public Parametro topeCinta = new Parametro(116.6f, "mm",
            "Escena: centro de la caja cuando toca la placa del final de la cinta (9V_38248_Bauplatte30x45_step008, x 1,5023). HBW.py deja la cinta 0,5 s más tras tapar I1: la caja se queda contra la placa y la cinta patina.");
        public Parametro posHorquillaEnCinta = new Parametro(18.6f, "mm", "Escena: centro de la caja al dejarla la horquilla en la cinta.");

        [Header("Pieza dentro de la caja")]
        public Parametro alturaPieza = new Parametro(12.5f, "mm", "Escena: malla de PiezaBase.prefab, como en la SLD.");
        public Parametro fondoCaja = new Parametro(4f, "mm", "Escena: grosor del fondo de la malla de la caja. Con 2 la pieza se metía en el fondo.");

        [Header("VGR fingido (solo sin el programa del VGR)")]
        public Parametro esperaDejar = new Parametro(0.5f, "s",
            "Suposición. Tiene que ser < 1 s: es lo que espera thread_HBW tras el acuse 2 antes de meter la caja.");
        public Parametro esperaCoger = new Parametro(2f, "s", "Suposición. El almacén tarda más de 8 s en volver a por la caja.");

        public float PasosColumna(int c) => c == 0 ? columna1 : c == 1 ? columna2 : columna3;
        public float PasosFila(int f) => f == 0 ? fila1 : f == 1 ? fila2 : fila3;
    }
}
