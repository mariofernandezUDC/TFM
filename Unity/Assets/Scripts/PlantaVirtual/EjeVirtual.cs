// EjeVirtual.cs · Eje movido por un motor SIN encoder, entre dos topes (M3). Reutilizable.
//
// La bandeja, el brazo y la mesa del MPO son esto mismo: un motor que gira y un final de carrera
// que avisa. Cinemático, como la cinta: v = (speed / 512) · vMax, sin aceleración ni frenada.
// (La frenada real está por medir: D006.9, punto 3.)
//
// Los topes son mecánicos: aunque el programa tarde en parar el motor, el eje no los atraviesa.

using System;
using UnityEngine;

namespace PlantaVirtual
{
    [Serializable]
    public class EjeVirtual
    {
        public string nombre;
        [SoloLectura, Tooltip("Posición, en mm (o en grados si el eje gira)")] public float posicion;
        [SoloLectura] public bool enMarcha;

        private float _vMax, _min, _max;

        public EjeVirtual(string nombre) { this.nombre = nombre; }

        public void Configurar(float vMax, float min, float max, float inicial)
        {
            _vMax = vMax; _min = min; _max = max;
            posicion = Mathf.Clamp(inicial, min, max);
        }

        /// <summary>Avanza dt segundos. Devuelve true si el motor se acaba de parar en este paso.</summary>
        public bool Avanzar(float dt, SalidaMotor motor)
        {
            bool antes = enMarcha;
            float f = motor.Fraccion;
            enMarcha = f != 0f;
            posicion = Mathf.Clamp(posicion + f * _vMax * dt, _min, _max);
            return antes && !enMarcha;
        }
    }

    /// <summary>
    /// Cilindro neumático de simple efecto (opción A de Mario, 2026-12-14): sale si su válvula está
    /// en ON Y hay aire; si falta cualquiera de las dos cosas, el muelle lo devuelve.
    /// </summary>
    [Serializable]
    public class CilindroVirtual
    {
        [SoloLectura, Tooltip("0 = reposo, 1 = extendido")] public float extension;

        public void Avanzar(float dt, bool valvula, bool hayAire, float tiempoExtension, float tiempoRetorno)
        {
            bool fuera = valvula && hayAire;
            float t = fuera ? tiempoExtension : tiempoRetorno;
            extension = t > 0f ? Mathf.MoveTowards(extension, fuera ? 1f : 0f, dt / t) : (fuera ? 1f : 0f);
        }
    }
}
