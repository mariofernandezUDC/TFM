// VirtualIO_TXT1.cs · Las E/S del TXT 1 (almacén, HBW) sobre el puente vio (D006.9, D006.10).
//
// Puertos según 02-DOCS/wiki/planta/Inventario de E-S.md. La comunicación está en PuenteVio.cs.
// Lo nuevo frente a los demás TXT: M2 y M4 llevan encoder. En out traen además `distance` y
// `orden`, y en in vuelve su contador (C2, C4) como {count, orden, fin}.

using System;
using UnityEngine;

namespace PlantaVirtual
{
    /// <summary>Contador de un motor con encoder, tal como viaja en in (D006.10).</summary>
    [Serializable]
    public struct CuentaEncoder
    {
        [Tooltip("Pasos dados en este movimiento. Siempre sube")] public int count;
        [Tooltip("Número del movimiento al que corresponde la cuenta")] public int orden;
        [Tooltip("true: ha llegado a la distancia pedida y el eje está parado")] public bool fin;
    }

    /// <summary>Imagen de entradas del TXT 1 (vio/txt1/in). Los nombres son las claves del JSON.</summary>
    [Serializable]
    public class EntradasTXT1
    {
        [Tooltip("Barrera del extremo de fuera de la cinta. true = oscuro (hay caja)")] public bool I1;
        [Tooltip("Barrera del extremo de dentro de la cinta. true = oscuro (hay caja)")] public bool I4;
        [Tooltip("Final de carrera: referencia del eje horizontal")] public bool I5;
        [Tooltip("Final de carrera: horquilla recogida")] public bool I6;
        [Tooltip("Final de carrera: horquilla extendida")] public bool I7;
        [Tooltip("Final de carrera: referencia del eje vertical (arriba)")] public bool I8;
        public CuentaEncoder C2;
        public CuentaEncoder C4;
    }

    /// <summary>Imagen de salidas del TXT 1. Inmutable (ver SalidasTXT5).</summary>
    public sealed class SalidasTXT1
    {
        public readonly SalidaMotor M1;          // cinta: CW = hacia fuera
        public readonly SalidaMotorEncoder M2;   // horizontal: CW = se aleja de la referencia
        public readonly SalidaMotor M3;          // horquilla: CW = se extiende
        public readonly SalidaMotorEncoder M4;   // vertical: CW = baja

        public SalidasTXT1(SalidaMotor m1, SalidaMotorEncoder m2, SalidaMotor m3, SalidaMotorEncoder m4)
        {
            M1 = m1; M2 = m2; M3 = m3; M4 = m4;
        }

        public static readonly SalidasTXT1 Segura = new SalidasTXT1(
            SalidaMotor.Parado, SalidaMotorEncoder.Parado, SalidaMotor.Parado, SalidaMotorEncoder.Parado);
    }

    public class VirtualIO_TXT1 : PuenteVio
    {
        [Header("Entradas (salen por vio/txt1/in a 100 Hz)")]
        public EntradasTXT1 entradas = new EntradasTXT1();

        [Header("Salidas que se aplican (lo recibido, o el estado seguro)")]
        [SoloLectura, Tooltip("Cinta, −1 a 1 (CW = + = hacia fuera)")] public float M1;
        [SoloLectura, Tooltip("Horizontal, −1 a 1 (CW = + = se aleja de la referencia)")] public float M2;
        [SoloLectura, Tooltip("Horquilla, −1 a 1 (CW = + = se extiende)")] public float M3;
        [SoloLectura, Tooltip("Vertical, −1 a 1 (CW = + = baja)")] public float M4;

        public SalidasTXT1 Salidas => (SalidasTXT1)OutAplicada;

        void Reset() { numeroTxt = 1; origenEntradas = OrigenEntradas.Planta; }

        /// <summary>La planta escribe aquí las entradas. Solo tiene efecto en modo Planta.</summary>
        public void EscribirEntradas(bool i1, bool i4, bool i5, bool i6, bool i7, bool i8, CuentaEncoder c2, CuentaEncoder c4)
        {
            if (origenEntradas != OrigenEntradas.Planta) return;
            entradas.I1 = i1; entradas.I4 = i4; entradas.I5 = i5; entradas.I6 = i6; entradas.I7 = i7; entradas.I8 = i8;
            entradas.C2 = c2; entradas.C4 = c4;
        }

        protected override string JsonEntradas() => JsonUtility.ToJson(entradas);
        protected override object OutSegura => SalidasTXT1.Segura;
        protected override object LeerOut(string texto, out string motivo) => LeerSalidas(texto, out motivo);

        protected override void CopiarSalidas()
        {
            SalidasTXT1 s = Salidas;
            M1 = s.M1.Fraccion; M2 = s.M2.motor.Fraccion; M3 = s.M3.Fraccion; M4 = s.M4.motor.Fraccion;
        }

        /// <summary>Devuelve la imagen de salidas, o null (con el motivo) si el mensaje no es válido.</summary>
        public static SalidasTXT1 LeerSalidas(string t, out string motivo)
        {
            if (!LectorOut.EsObjeto(ref t, out motivo) ||
                !LectorOut.Motor(t, "M1", out SalidaMotor m1, out motivo) ||
                !LectorOut.MotorEncoder(t, "M2", out SalidaMotorEncoder m2, out motivo) ||
                !LectorOut.Motor(t, "M3", out SalidaMotor m3, out motivo) ||
                !LectorOut.MotorEncoder(t, "M4", out SalidaMotorEncoder m4, out motivo))
                return null;
            return new SalidasTXT1(m1, m2, m3, m4);
        }
    }
}
