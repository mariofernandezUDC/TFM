// VirtualIO_TXT4.cs · Las E/S del TXT 4 (mesa giratoria, fresa y cinta del MPO) sobre el puente vio (M3, D006.9).
//
// Puertos según 02-DOCS/wiki/planta/Inventario de E-S.md. La comunicación está en PuenteVio.cs.

using System;
using UnityEngine;

namespace PlantaVirtual
{
    /// <summary>Imagen de entradas del TXT 4 (vio/txt4/in). Los nombres son las claves del JSON.</summary>
    [Serializable]
    public class EntradasTXT4
    {
        [Tooltip("Final de carrera: mesa frente al brazo")] public bool I1;
        [Tooltip("Final de carrera: mesa frente a la fresa")] public bool I2;
        [Tooltip("Final de carrera: mesa frente a la cinta")] public bool I3;
        [Tooltip("Barrera del final de la cinta. true = oscuro (hay pieza)")] public bool I4;
        [Tooltip("Final de carrera: brazo sobre la mesa (para el motor M2 del TXT 3)")] public bool I5;
    }

    /// <summary>Imagen de salidas del TXT 4. Inmutable (ver SalidasTXT5).</summary>
    public sealed class SalidasTXT4
    {
        public readonly SalidaMotor M1;   // mesa: CW = brazo → fresa → cinta
        public readonly SalidaMotor M2;   // fresa
        public readonly SalidaMotor M3;   // cinta de salida: CW = hacia la SLD
        public readonly bool O7, O8;      // expulsor, compresor (da aire a TODO el MPO)

        public SalidasTXT4(SalidaMotor m1, SalidaMotor m2, SalidaMotor m3, bool o7, bool o8)
        {
            M1 = m1; M2 = m2; M3 = m3; O7 = o7; O8 = o8;
        }

        public static readonly SalidasTXT4 Segura =
            new SalidasTXT4(SalidaMotor.Parado, SalidaMotor.Parado, SalidaMotor.Parado, false, false);
    }

    public class VirtualIO_TXT4 : PuenteVio
    {
        [Header("Entradas (salen por vio/txt4/in a 100 Hz)")]
        public EntradasTXT4 entradas = new EntradasTXT4();

        [Header("Salidas que se aplican (lo recibido, o el estado seguro)")]
        [SoloLectura, Tooltip("Mesa, −1 a 1 (CW = + = brazo → fresa → cinta)")] public float M1;
        [SoloLectura, Tooltip("Fresa, −1 a 1")] public float M2;
        [SoloLectura, Tooltip("Cinta de salida, −1 a 1 (CW = + = hacia la SLD)")] public float M3;
        [SoloLectura, Tooltip("Expulsor")] public bool O7;
        [SoloLectura, Tooltip("Compresor")] public bool O8;

        public SalidasTXT4 Salidas => (SalidasTXT4)OutAplicada;

        void Reset() { numeroTxt = 4; origenEntradas = OrigenEntradas.Planta; }

        /// <summary>La planta escribe aquí las entradas. Solo tiene efecto en modo Planta.</summary>
        public void EscribirEntradas(bool i1, bool i2, bool i3, bool i4, bool i5)
        {
            if (origenEntradas != OrigenEntradas.Planta) return;
            entradas.I1 = i1; entradas.I2 = i2; entradas.I3 = i3; entradas.I4 = i4; entradas.I5 = i5;
        }

        protected override string JsonEntradas() => JsonUtility.ToJson(entradas);
        protected override object OutSegura => SalidasTXT4.Segura;
        protected override object LeerOut(string texto, out string motivo) => LeerSalidas(texto, out motivo);

        protected override void CopiarSalidas()
        {
            SalidasTXT4 s = Salidas;
            M1 = s.M1.Fraccion; M2 = s.M2.Fraccion; M3 = s.M3.Fraccion;
            O7 = s.O7; O8 = s.O8;
        }

        /// <summary>Devuelve la imagen de salidas, o null (con el motivo) si el mensaje no es válido.</summary>
        public static SalidasTXT4 LeerSalidas(string t, out string motivo)
        {
            if (!LectorOut.EsObjeto(ref t, out motivo) ||
                !LectorOut.Motor(t, "M1", out SalidaMotor m1, out motivo) ||
                !LectorOut.Motor(t, "M2", out SalidaMotor m2, out motivo) ||
                !LectorOut.Motor(t, "M3", out SalidaMotor m3, out motivo) ||
                !LectorOut.Bool(t, "O7", out bool o7, out motivo) || !LectorOut.Bool(t, "O8", out bool o8, out motivo))
                return null;
            return new SalidasTXT4(m1, m2, m3, o7, o8);
        }
    }
}
