// VirtualIO_TXT0.cs · Las E/S del TXT 0, el maestro (cámara y semáforo, SSC) sobre el puente vio.
//
// Puertos según 02-DOCS/wiki/planta/Inventario de E-S.md. La comunicación está en PuenteVio.cs, y los
// motores con encoder viajan como en el TXT 1 (D006.10). El sensor ambiental y las imágenes de la
// cámara no son bornes del TXT: no viajan.

using System;
using UnityEngine;

namespace PlantaVirtual
{
    /// <summary>Imagen de entradas del TXT 0 (vio/txt0/in). Los nombres son las claves del JSON.</summary>
    [Serializable]
    public class EntradasTXT0
    {
        [Tooltip("Final de carrera: referencia del giro")] public bool I1;
        [Tooltip("Final de carrera: referencia de la inclinación")] public bool I2;
        [Tooltip("LDR, ohmios. Más luz, menos ohmios")] public int I3;
        [Tooltip("En la planta real no hay nada conectado")] public bool I8;
        public CuentaEncoder C1;
        public CuentaEncoder C2;
    }

    /// <summary>Imagen de salidas del TXT 0. Inmutable (ver SalidasTXT5). Los LED, de 0 a 512.</summary>
    public sealed class SalidasTXT0
    {
        public readonly SalidaMotorEncoder M1;   // giro: CW = se aleja de la referencia
        public readonly SalidaMotorEncoder M2;   // inclinación: CW = sube
        public readonly int O5;                  // LED de conexión
        public readonly int O6;                  // semáforo: rojo
        public readonly int O7;                  // semáforo: amarillo
        public readonly int O8;                  // semáforo: verde

        public SalidasTXT0(SalidaMotorEncoder m1, SalidaMotorEncoder m2, int o5, int o6, int o7, int o8)
        {
            M1 = m1; M2 = m2; O5 = o5; O6 = o6; O7 = o7; O8 = o8;
        }

        public static readonly SalidasTXT0 Segura = new SalidasTXT0(SalidaMotorEncoder.Parado, SalidaMotorEncoder.Parado, 0, 0, 0, 0);
    }

    public class VirtualIO_TXT0 : PuenteVio
    {
        [Header("Entradas (salen por vio/txt0/in a 100 Hz)")]
        public EntradasTXT0 entradas = new EntradasTXT0();

        [Header("Salidas que se aplican (lo recibido, o el estado seguro)")]
        [SoloLectura, Tooltip("Giro, −1 a 1 (CW = + = se aleja de la referencia)")] public float M1;
        [SoloLectura, Tooltip("Inclinación, −1 a 1 (CW = + = sube)")] public float M2;
        [SoloLectura, Tooltip("LED de conexión, 0 a 512")] public int O5;
        [SoloLectura, Tooltip("Semáforo rojo, 0 a 512")] public int O6;
        [SoloLectura, Tooltip("Semáforo amarillo, 0 a 512")] public int O7;
        [SoloLectura, Tooltip("Semáforo verde, 0 a 512")] public int O8;

        public SalidasTXT0 Salidas => (SalidasTXT0)OutAplicada;

        void Reset() { numeroTxt = 0; origenEntradas = OrigenEntradas.Planta; }

        /// <summary>La planta escribe aquí las entradas. Solo tiene efecto en modo Planta.</summary>
        public void EscribirEntradas(bool i1, bool i2, int i3, CuentaEncoder c1, CuentaEncoder c2)
        {
            if (origenEntradas != OrigenEntradas.Planta) return;
            entradas.I1 = i1; entradas.I2 = i2; entradas.I3 = i3; entradas.C1 = c1; entradas.C2 = c2;
        }

        protected override string JsonEntradas() => JsonUtility.ToJson(entradas);
        protected override object OutSegura => SalidasTXT0.Segura;
        protected override object LeerOut(string texto, out string motivo) => LeerSalidas(texto, out motivo);

        protected override void CopiarSalidas()
        {
            SalidasTXT0 s = Salidas;
            M1 = s.M1.motor.Fraccion; M2 = s.M2.motor.Fraccion;
            O5 = s.O5; O6 = s.O6; O7 = s.O7; O8 = s.O8;
        }

        /// <summary>Devuelve la imagen de salidas, o null (con el motivo) si el mensaje no es válido.</summary>
        public static SalidasTXT0 LeerSalidas(string t, out string motivo)
        {
            if (!LectorOut.EsObjeto(ref t, out motivo) ||
                !LectorOut.MotorEncoder(t, "M1", out SalidaMotorEncoder m1, out motivo) ||
                !LectorOut.MotorEncoder(t, "M2", out SalidaMotorEncoder m2, out motivo) ||
                !LectorOut.Brillo(t, "O5", out int o5, out motivo) || !LectorOut.Brillo(t, "O6", out int o6, out motivo) ||
                !LectorOut.Brillo(t, "O7", out int o7, out motivo) || !LectorOut.Brillo(t, "O8", out int o8, out motivo))
                return null;
            return new SalidasTXT0(m1, m2, o5, o6, o7, o8);
        }
    }
}
