// VirtualIO_TXT3.cs · Las E/S del TXT 3 (horno y brazo del MPO) sobre el puente vio (M3, D006.9).
//
// Puertos según 02-DOCS/wiki/planta/Inventario de E-S.md. La comunicación está en PuenteVio.cs.

using System;
using UnityEngine;

namespace PlantaVirtual
{
    /// <summary>Imagen de entradas del TXT 3 (vio/txt3/in). Los nombres son las claves del JSON.</summary>
    [Serializable]
    public class EntradasTXT3
    {
        [Tooltip("Final de carrera: bandeja dentro del horno")] public bool I1;
        [Tooltip("Final de carrera: bandeja fuera del horno")] public bool I2;
        [Tooltip("Final de carrera: brazo sobre el horno")] public bool I3;
        [Tooltip("Barrera de la entrada del horno. true = oscuro (hay pieza)")] public bool I5;
    }

    /// <summary>Imagen de salidas del TXT 3. Inmutable (ver SalidasTXT5).</summary>
    public sealed class SalidasTXT3
    {
        public readonly SalidaMotor M1;        // bandeja: CW = hacia dentro
        public readonly SalidaMotor M2;        // brazo: CW = hacia el horno
        public readonly bool O5, O6, O7;       // vacío, bajar brazo, abrir puerta
        public readonly int O8;                // luz del horno, 0–512

        public SalidasTXT3(SalidaMotor m1, SalidaMotor m2, bool o5, bool o6, bool o7, int o8)
        {
            M1 = m1; M2 = m2; O5 = o5; O6 = o6; O7 = o7; O8 = o8;
        }

        public static readonly SalidasTXT3 Segura =
            new SalidasTXT3(SalidaMotor.Parado, SalidaMotor.Parado, false, false, false, 0);
    }

    public class VirtualIO_TXT3 : PuenteVio
    {
        [Header("Entradas (salen por vio/txt3/in a 100 Hz)")]
        public EntradasTXT3 entradas = new EntradasTXT3();

        [Header("Salidas que se aplican (lo recibido, o el estado seguro)")]
        [SoloLectura, Tooltip("Bandeja, −1 a 1 (CW = + = hacia dentro)")] public float M1;
        [SoloLectura, Tooltip("Brazo, −1 a 1 (CW = + = hacia el horno)")] public float M2;
        [SoloLectura, Tooltip("Vacío de la ventosa")] public bool O5;
        [SoloLectura, Tooltip("Bajar el brazo")] public bool O6;
        [SoloLectura, Tooltip("Abrir la puerta")] public bool O7;
        [SoloLectura, Tooltip("Luz del horno, 0–512")] public int O8;

        public SalidasTXT3 Salidas => (SalidasTXT3)OutAplicada;

        void Reset() { numeroTxt = 3; origenEntradas = OrigenEntradas.Planta; }

        /// <summary>La planta escribe aquí las entradas. Solo tiene efecto en modo Planta.</summary>
        public void EscribirEntradas(bool i1, bool i2, bool i3, bool i5)
        {
            if (origenEntradas != OrigenEntradas.Planta) return;
            entradas.I1 = i1; entradas.I2 = i2; entradas.I3 = i3; entradas.I5 = i5;
        }

        protected override string JsonEntradas() => JsonUtility.ToJson(entradas);
        protected override object OutSegura => SalidasTXT3.Segura;
        protected override object LeerOut(string texto, out string motivo) => LeerSalidas(texto, out motivo);

        protected override void CopiarSalidas()
        {
            SalidasTXT3 s = Salidas;
            M1 = s.M1.Fraccion; M2 = s.M2.Fraccion;
            O5 = s.O5; O6 = s.O6; O7 = s.O7; O8 = s.O8;
        }

        /// <summary>Devuelve la imagen de salidas, o null (con el motivo) si el mensaje no es válido.</summary>
        public static SalidasTXT3 LeerSalidas(string t, out string motivo)
        {
            if (!LectorOut.EsObjeto(ref t, out motivo) ||
                !LectorOut.Motor(t, "M1", out SalidaMotor m1, out motivo) ||
                !LectorOut.Motor(t, "M2", out SalidaMotor m2, out motivo) ||
                !LectorOut.Bool(t, "O5", out bool o5, out motivo) || !LectorOut.Bool(t, "O6", out bool o6, out motivo) ||
                !LectorOut.Bool(t, "O7", out bool o7, out motivo) || !LectorOut.Brillo(t, "O8", out int o8, out motivo))
                return null;
            return new SalidasTXT3(m1, m2, o5, o6, o7, o8);
        }
    }
}
