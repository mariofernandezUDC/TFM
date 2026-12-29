// ParametrosVGR.cs · Todos los valores mecánicos del robot (VGR) y de la DPS virtuales, en un solo sitio.
//
// Misma idea que en las demás estaciones: cada valor lleva su unidad, si es provisional y de dónde
// sale. TODO es provisional hasta medirlo en la maqueta. Orígenes:
//   - "Programa": VGR.py, VGR_Axes1Ref.py, Axes1Ref.py, DPS.py.
//   - "Grabación real": Unity/Assets/DatosSimulacion/datosPieza{Blanca,Roja,Azul}.json (dt/vgr/*, julio de 2026).
//   - "Escena": calibración de Adrián en ControladorVGR_mqtt y mallas de PlantaVirtual.unity.
//   - "Suposición": sin dato; se elige un valor razonable.
//
// Las posiciones de cada estación (DSI, HBW, MPO…) NO están aquí: las manda el programa, en pasos.

using UnityEngine;

namespace PlantaVirtual
{
    [CreateAssetMenu(fileName = "ParametrosVGR", menuName = "Planta virtual/Parámetros VGR")]
    public class ParametrosVGR : ScriptableObject
    {
        [Header("Cuánto se mueve cada eje por paso · LO PRIMERO QUE HAY QUE MEDIR EN LA MAQUETA")]
        public Parametro gradosPorPasoGiro = new Parametro(0.19588f, "°/paso",
            "Escena: de 267,63° a −5,63° (unityRot_Min y unityRot_Max) en 1395 pasos.");
        public Parametro mmPorPasoVertical = new Parametro(0.1279f, "mm/paso",
            "Escena: 143,3 mm entre unityVert_Min y unityVert_Max / 1120 pasos.");
        public Parametro mmPorPasoExtension = new Parametro(0.1294f, "mm/paso",
            "Escena: 132,0 mm entre unityExt_Min y unityExt_Max / 1020 pasos.");

        [Header("Giro (M1, C1, I1) · 0 = referencia, CW = se aleja (hacia el almacén)")]
        public Parametro vGiroCW = new Parametro(159f, "pasos/s", "Grabación real, a 512.");
        public Parametro vGiroCCW = new Parametro(178f, "pasos/s", "Grabación real, a 512.");
        public Parametro maxGiro = new Parametro(1510f, "pasos", "Suposición: tope 10 pasos después del límite del programa (1500, Axes1Ref.py).");

        [Header("Vertical (M2, C2, I2) · 0 = arriba, CW = baja")]
        public Parametro vVerticalCW = new Parametro(191f, "pasos/s", "Grabación real, a 512, bajando.");
        public Parametro vVerticalCCW = new Parametro(157f, "pasos/s", "Grabación real, a 512, subiendo.");
        public Parametro maxVertical = new Parametro(910f, "pasos", "Suposición: tope 10 pasos después del límite del programa (900, Axes1Ref.py).");

        [Header("Brazo (M3, C3, I3) · 0 = recogido, CW = se extiende")]
        public Parametro vExtensionCW = new Parametro(183f, "pasos/s", "Grabación real, a 512.");
        public Parametro vExtensionCCW = new Parametro(167f, "pasos/s", "Grabación real, a 512.");
        public Parametro maxExtension = new Parametro(960f, "pasos", "Suposición: tope 10 pasos después del límite del programa (950, Axes1Ref.py).");

        [Header("Los tres ejes")]
        public Parametro sobrecarreraEjes = new Parametro(20f, "pasos", "Suposición: lo que pueden pasarse del final de carrera antes del tope.");
        public Parametro inicialGiro = new Parametro(445f, "pasos", "Programa: donde aparca parkVGR() (VGR.py).");
        public Parametro inicialVertical = new Parametro(865f, "pasos", "Programa: donde aparca parkVGR() (VGR.py).");
        public Parametro inicialExtension = new Parametro(10f, "pasos", "Programa: donde aparca parkVGR() (VGR.py).");

        [Header("Ventosa (O7 compresor, O8 válvula)")]
        public Parametro tiempoPresion = new Parametro(0.2f, "s",
            "Suposición, como en la SLD y el MPO. VGR.py enciende el compresor 2 s antes de abrir la válvula.");
        public Parametro toleranciaAgarre = new Parametro(17.5f, "mm",
            "Escena: radioBusquedaVentosa de Adrián. Distancia máxima, vista desde arriba, entre la ventosa y el centro de la pieza.");
        public Parametro alturaAgarre = new Parametro(12f, "mm",
            "Suposición: distancia máxima en altura entre la punta y la cara de arriba de la pieza. En las rampas de la SLD quedan 8 mm; en la maqueta la ventosa toca.");
        public Parametro toleranciaDejar = new Parametro(30f, "mm",
            "Suposición: lo lejos del centro de un apoyo que se puede soltar la pieza; el apoyo tiene bordes y queda centrada. Es grande por la salida (DSO): la ventosa llega a unos 13 mm de donde se apoya la pieza.");

        [Header("Sensores de la DPS")]
        public Parametro tensionBlanca = new Parametro(675f, "mV", "Suposición: centro del rango blanco de DPS.py, 200 ≤ v < 1150.");
        public Parametro tensionRoja = new Parametro(1225f, "mV", "Suposición: centro del rango rojo de DPS.py, 1150 ≤ v < 1300. Solo tiene 150 mV de ancho.");
        public Parametro tensionAzul = new Parametro(1650f, "mV", "Suposición: centro del rango azul de DPS.py, 1300 ≤ v < 2000.");
        public Parametro tensionSinPieza = new Parametro(2500f, "mV", "Suposición: fuera de los tres rangos, como en la SLD.");
        public Parametro radioColor = new Parametro(12.5f, "mm", "Suposición: el sensor ve la pieza si su centro está a menos de esto, visto desde arriba.");
        public Parametro alcanceColor = new Parametro(25f, "mm", "Suposición: altura máxima de la pieza sobre el sensor. En la posición del programa quedan 19 mm.");
        public Parametro radioNfc = new Parametro(20f, "mm", "Suposición: el lector (60 × 60 mm) ve el chip si el centro de la pieza está a menos de esto.");
        public Parametro alcanceNfc = new Parametro(20f, "mm", "Suposición: altura máxima de la pieza sobre el lector. En la posición del programa quedan 5 mm.");
        public Parametro medioHaz = new Parametro(20f, "mm", "Suposición: el emisor y el receptor de las barreras quedan a esta distancia del centro del apoyo.");

        [Header("Entrada y salida · distancias desde el centro de su placa, + = hacia la entrada (z de la escena)")]
        public Parametro asientoEntrada = new Parametro(6.5f, "mm",
            "Escena: la pieza apoyada contra los dos topes redondos (9V_163201). En el centro de la placa los atravesaría.");
        public Parametro asientoSalida = new Parametro(-7f, "mm", "Escena: lo mismo, en la salida.");
        public Parametro hazEntrada = new Parametro(12.4f, "mm", "Escena: centro de SensorEntradaPieza (z 2,7133).");
        public Parametro hazSalida = new Parametro(-11.9f, "mm", "Escena: centro de SensorSalidaPieza (z 2,6998).");

        [Header("Pieza")]
        public Parametro alturaPieza = new Parametro(12.5f, "mm", "Escena: malla de PiezaBase.prefab, como en la SLD.");
    }
}
