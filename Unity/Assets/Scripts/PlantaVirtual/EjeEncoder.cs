// EjeEncoder.cs · Eje movido por un motor CON encoder (D006.10). Lo usan el HBW y el VGR.
//
// La posición va en PASOS de encoder, que es lo que cuenta el programa original. Pasarla a mm de la
// escena es cosa de la planta (ParametrosHBW, ParametrosVGR).
//
// Hace el trabajo que en el TXT hace el firmware: cuenta los pasos de cada movimiento y para en el
// paso exacto. Si parase Python, llegaría tarde y el eje perdería pasos en cada movimiento.
//
// Cinemático, como EjeVirtual: sin aceleración ni frenada. Lleva dos velocidades porque en la
// maqueta los ejes no van igual en los dos sentidos.

using System;
using UnityEngine;

namespace PlantaVirtual
{
    [Serializable]
    public class EjeEncoder
    {
        public string nombre;
        [SoloLectura, Tooltip("Posición real del eje, en pasos. 0 = donde se suelta el final de carrera de referencia")] public double posicion;
        [SoloLectura] public bool enMarcha;
        [SoloLectura, Tooltip("Lo que viaja en in: pasos de este movimiento, su número de orden y si ha acabado")] public CuentaEncoder cuenta;

        private double _pasos;                       // cuenta de este movimiento, con decimales
        private float _vCW, _vCCW, _min, _max;

        public EjeEncoder(string nombre) { this.nombre = nombre; }

        /// <summary>Velocidades en pasos/s a 512, y topes mecánicos en pasos.</summary>
        public void Configurar(float vCW, float vCCW, float min, float max, float inicial)
        {
            _vCW = vCW; _vCCW = vCCW; _min = min; _max = max;
            posicion = Mathf.Clamp(inicial, min, max);
        }

        /// <summary>Avanza dt segundos. Devuelve true si el eje se acaba de parar en este paso.</summary>
        public bool Avanzar(float dt, SalidaMotorEncoder m)
        {
            bool antes = enMarcha;
            // Orden nueva: contador a cero. En estado seguro no hay orden (-1): el movimiento queda en pausa.
            if (m.orden >= 0 && m.orden != cuenta.orden)
            {
                _pasos = 0;
                cuenta = new CuentaEncoder { orden = m.orden };
            }

            float f = m.motor.Fraccion;
            enMarcha = f != 0f && !cuenta.fin;
            if (enMarcha)
            {
                double paso = Math.Abs(f) * (f > 0f ? _vCW : _vCCW) * dt;
                bool llega = m.distance >= 0 && _pasos + paso >= m.distance;
                if (llega) paso = m.distance - _pasos;
                // Contra un tope el eje no gira, así que el encoder tampoco cuenta.
                double nueva = Math.Min(_max, Math.Max(_min, posicion + (f > 0f ? paso : -paso)));
                double dado = Math.Abs(nueva - posicion);
                posicion = nueva;
                _pasos += dado;
                cuenta.count = (int)Math.Round(_pasos);
                if (llega && dado >= paso - 1e-6) { cuenta.fin = true; enMarcha = false; }
            }
            return antes && !enMarcha;
        }
    }
}
