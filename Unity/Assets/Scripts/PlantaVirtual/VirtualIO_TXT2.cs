// VirtualIO_TXT2.cs · Las E/S del TXT 2 (robot VGR y estación de entrada y salida, DPS) sobre el puente vio.
//
// Puertos según 02-DOCS/wiki/planta/Inventario de E-S.md. La comunicación está en PuenteVio.cs, y los
// motores con encoder viajan como en el TXT 1 (D006.10). C4 es un borne de contador, pero lleva un
// fototransistor: viaja como estado (true = oscuro), igual que el C1 de la SLD.

using System;
using UnityEngine;

namespace PlantaVirtual
{
    /// <summary>Imagen de entradas del TXT 2 (vio/txt2/in). Los nombres son las claves del JSON.</summary>
    [Serializable]
    public class EntradasTXT2
    {
        [Tooltip("Final de carrera: referencia del giro")] public bool I1;
        [Tooltip("Final de carrera: referencia del eje vertical (arriba)")] public bool I2;
        [Tooltip("Final de carrera: brazo recogido")] public bool I3;
        [Tooltip("Barrera de la entrada (DSI). true = oscuro (hay pieza)")] public bool I7;
        [Tooltip("Sensor de color de la DPS, mV")] public int I8;
        public CuentaEncoder C1;
        public CuentaEncoder C2;
        public CuentaEncoder C3;
        [Tooltip("Barrera de la salida (DSO). true = oscuro (hay pieza)")] public bool C4;
    }

    /// <summary>Imagen de salidas del TXT 2. Inmutable (ver SalidasTXT5).</summary>
    public sealed class SalidasTXT2
    {
        public readonly SalidaMotorEncoder M1;   // giro: CW = se aleja de la referencia
        public readonly SalidaMotorEncoder M2;   // vertical: CW = baja
        public readonly SalidaMotorEncoder M3;   // brazo: CW = se extiende
        public readonly bool O7;                 // compresor
        public readonly bool O8;                 // válvula de vacío

        public SalidasTXT2(SalidaMotorEncoder m1, SalidaMotorEncoder m2, SalidaMotorEncoder m3, bool o7, bool o8)
        {
            M1 = m1; M2 = m2; M3 = m3; O7 = o7; O8 = o8;
        }

        public static readonly SalidasTXT2 Segura = new SalidasTXT2(
            SalidaMotorEncoder.Parado, SalidaMotorEncoder.Parado, SalidaMotorEncoder.Parado, false, false);
    }

    public class VirtualIO_TXT2 : PuenteVio
    {
        [Header("Entradas (salen por vio/txt2/in a 100 Hz)")]
        public EntradasTXT2 entradas = new EntradasTXT2();

        [Header("Salidas que se aplican (lo recibido, o el estado seguro)")]
        [SoloLectura, Tooltip("Giro, −1 a 1 (CW = + = se aleja de la referencia)")] public float M1;
        [SoloLectura, Tooltip("Vertical, −1 a 1 (CW = + = baja)")] public float M2;
        [SoloLectura, Tooltip("Brazo, −1 a 1 (CW = + = se extiende)")] public float M3;
        [SoloLectura, Tooltip("Compresor")] public bool O7;
        [SoloLectura, Tooltip("Válvula de vacío")] public bool O8;

        public SalidasTXT2 Salidas => (SalidasTXT2)OutAplicada;

        void Reset() { numeroTxt = 2; origenEntradas = OrigenEntradas.Planta; }

        /// <summary>La planta escribe aquí las entradas. Solo tiene efecto en modo Planta.</summary>
        public void EscribirEntradas(bool i1, bool i2, bool i3, bool i7, int i8,
                                     CuentaEncoder c1, CuentaEncoder c2, CuentaEncoder c3, bool c4)
        {
            if (origenEntradas != OrigenEntradas.Planta) return;
            entradas.I1 = i1; entradas.I2 = i2; entradas.I3 = i3; entradas.I7 = i7; entradas.I8 = i8;
            entradas.C1 = c1; entradas.C2 = c2; entradas.C3 = c3; entradas.C4 = c4;
        }

        protected override string JsonEntradas() => JsonUtility.ToJson(entradas);
        protected override object OutSegura => SalidasTXT2.Segura;
        protected override object LeerOut(string texto, out string motivo) => LeerSalidas(texto, out motivo);

        protected override void CopiarSalidas()
        {
            SalidasTXT2 s = Salidas;
            M1 = s.M1.motor.Fraccion; M2 = s.M2.motor.Fraccion; M3 = s.M3.motor.Fraccion;
            O7 = s.O7; O8 = s.O8;
        }

        /// <summary>Devuelve la imagen de salidas, o null (con el motivo) si el mensaje no es válido.</summary>
        public static SalidasTXT2 LeerSalidas(string t, out string motivo)
        {
            if (!LectorOut.EsObjeto(ref t, out motivo) ||
                !LectorOut.MotorEncoder(t, "M1", out SalidaMotorEncoder m1, out motivo) ||
                !LectorOut.MotorEncoder(t, "M2", out SalidaMotorEncoder m2, out motivo) ||
                !LectorOut.MotorEncoder(t, "M3", out SalidaMotorEncoder m3, out motivo) ||
                !LectorOut.Bool(t, "O7", out bool o7, out motivo) || !LectorOut.Bool(t, "O8", out bool o8, out motivo))
                return null;
            return new SalidasTXT2(m1, m2, m3, o7, o8);
        }
    }
}
