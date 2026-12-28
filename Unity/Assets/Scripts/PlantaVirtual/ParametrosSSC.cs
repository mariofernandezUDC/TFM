// ParametrosSSC.cs · Todos los valores de la cámara y el semáforo (SSC) virtuales, en un solo sitio.
//
// Misma idea que en las demás estaciones: cada valor lleva su unidad y de dónde sale. TODO es
// provisional hasta medirlo en la maqueta. Orígenes:
//   - "Programa": SSC_PTU.py, SSC_PTU_Axes1Ref.py, Axes1Ref.py, FactoryCalibDefault.json.
//   - "Grabación real": datosPieza{Blanca,Roja,Azul}.json (i/ldr). La cámara no se mueve en ninguna.
//   - "Escena": calibración de Adrián en ControladorCamaraSSC.
//   - "Suposición": sin dato; se elige un valor razonable.
//
// Las posiciones (centro, almacén, aparcada) NO están aquí: las manda el programa, en pasos.

using UnityEngine;

namespace PlantaVirtual
{
    [CreateAssetMenu(fileName = "ParametrosSSC", menuName = "Planta virtual/Parámetros SSC")]
    public class ParametrosSSC : ScriptableObject
    {
        [Header("Giro (M1, C1, I1) · CW = se aleja de la referencia")]
        public Parametro anguloGiro0 = new Parametro(263.28f, "°", "Escena: unityPanMinY, el ángulo con el giro en la referencia.");
        public Parametro gradosPorPasoGiro = new Parametro(0.09466f, "°/paso",
            "Escena: 146,7° en 1550 pasos. El programa cuenta 10 pasos por grado (0,1), que es casi lo mismo.");
        public Parametro vGiro = new Parametro(170f, "pasos/s",
            "Suposición, a 512: como los motores con encoder del VGR y el HBW (156 a 191). En las grabaciones la cámara no se mueve.");
        public Parametro maxGiro = new Parametro(1560f, "pasos", "Suposición: tope 10 pasos después del límite del programa (1550, Axes1Ref.py).");

        [Header("Inclinación (M2, C2, I2) · CW = sube")]
        public Parametro anguloInclinacion0 = new Parametro(250f, "°", "Escena: unityTiltMinZ, el ángulo con la inclinación en la referencia.");
        public Parametro gradosPorPasoInclinacion = new Parametro(0.17857f, "°/paso",
            "Escena: 125° en 700 pasos. NO CUADRA con el programa, que cuenta 10 pasos por grado (serían 70°). Hay que medirlo.");
        public Parametro vInclinacion = new Parametro(170f, "pasos/s", "Suposición, a 512: igual que el giro.");
        public Parametro maxInclinacion = new Parametro(710f, "pasos", "Suposición: tope 10 pasos después del límite del programa (700, Axes1Ref.py).");

        [Header("Los dos ejes")]
        public Parametro sobrecarreraEjes = new Parametro(20f, "pasos", "Suposición: lo que pueden pasarse del final de carrera antes del tope.");
        public Parametro inicialGiro = new Parametro(925f, "pasos", "Programa: posición aparcada (Park).");
        public Parametro inicialInclinacion = new Parametro(100f, "pasos", "Programa: posición aparcada (Park).");

        [Header("Luz ambiente (I3) y luces")]
        public Parametro resistenciaLdr = new Parametro(5300f, "Ω", "Grabación real: entre 4734 y 5927. Ninguna estación decide nada con este valor.");
        public Parametro campoVision = new Parametro(50f, "°", "Suposición: campo de visión vertical de la cámara. Solo afecta a la vista que se enseña con la tecla C.");
    }
}
