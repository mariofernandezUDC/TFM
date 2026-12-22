// VirtualIO_TXT.cs · Las E/S del TXT 5 (SLD) sobre el puente vio (F0.5).
//
// Aquí solo está lo propio del TXT 5: su imagen de entradas, su imagen de salidas y cómo se
// valida. La comunicación (100 Hz, latido, estado seguro, hombre muerto) está en PuenteVio.cs.

using System;
using UnityEngine;

namespace PlantaVirtual
{
    /// <summary>
    /// Imagen de entradas del TXT 5 (vio/txt5/in). Los nombres de los campos son
    /// las claves del JSON, por eso se llaman I1, I2... (D006.4).
    /// </summary>
    [Serializable]
    public class EntradasTXT5
    {
        [Tooltip("Barrera de entrada. true = oscuro (hay pieza)")] public bool I1 = false;
        [Tooltip("Sensor de color, en la escala de get_voltage(). 2500 = sin pieza")]
        [Range(0, 3000)] public int I2 = 2500;
        [Tooltip("Barrera de los cilindros. true = oscuro")] public bool I3 = false;
        [Tooltip("Barrera de la rampa blanca. true = oscuro")] public bool I6 = false;
        [Tooltip("Barrera de la rampa roja. true = oscuro")] public bool I7 = false;
        [Tooltip("Barrera de la rampa azul. true = oscuro")] public bool I8 = false;
        [Tooltip("Pulsador contador de la cinta (estado, no cuenta: D006.2)")] public bool C1 = false;
    }

    /// <summary>Motor M1 tal como viaja en vio/txt5/out (D006.4).</summary>
    [Serializable]
    public class MotorVio
    {
        public int speed;        // 0–512
        public string dir = "CW"; // "CW" o "CCW"
        public bool running;
    }

    /// <summary>
    /// Imagen de salidas del TXT 5. Inmutable una vez creada: el hilo de red la
    /// crea entera y la sustituye de golpe, así nadie ve media imagen.
    /// </summary>
    public sealed class SalidasTXT5
    {
        public readonly int M1_speed;
        public readonly string M1_dir;
        public readonly bool M1_running;
        public readonly bool O5, O6, O7, O8;

        public SalidasTXT5(int speed, string dir, bool running, bool o5, bool o6, bool o7, bool o8)
        {
            M1_speed = speed; M1_dir = dir; M1_running = running;
            O5 = o5; O6 = o6; O7 = o7; O8 = o8;
        }

        /// <summary>Estado seguro (D006.3): motor parado y todas las válvulas cerradas.</summary>
        public static readonly SalidasTXT5 Segura = new SalidasTXT5(0, "CW", false, false, false, false, false);
    }

    public class VirtualIO_TXT : PuenteVio
    {
        [Header("Entradas (salen por vio/txt5/in a 100 Hz)")]
        public EntradasTXT5 entradas = new EntradasTXT5();

        /// <summary>
        /// La planta virtual escribe aquí las entradas (F0.6). Solo tiene efecto en modo Planta:
        /// en modo Manual mandan las del Inspector. Llamar antes del Update de este componente.
        /// </summary>
        public void EscribirEntradas(bool i1, int i2, bool i3, bool i6, bool i7, bool i8, bool c1)
        {
            if (origenEntradas != OrigenEntradas.Planta) return;
            entradas.I1 = i1; entradas.I2 = i2; entradas.I3 = i3;
            entradas.I6 = i6; entradas.I7 = i7; entradas.I8 = i8; entradas.C1 = c1;
        }

        [Header("Salidas que se aplican (lo recibido, o el estado seguro)")]
        [SoloLectura] public int M1_speed;
        [SoloLectura] public string M1_dir = "CW";
        [SoloLectura] public bool M1_running;
        [SoloLectura] public bool O5;
        [SoloLectura] public bool O6;
        [SoloLectura] public bool O7;
        [SoloLectura] public bool O8;

        /// <summary>Salidas que hay que aplicar a la planta: lo último recibido, o el estado seguro.</summary>
        public SalidasTXT5 Salidas => (SalidasTXT5)OutAplicada;

        protected override string JsonEntradas() => JsonUtility.ToJson(entradas);
        protected override object OutSegura => SalidasTXT5.Segura;
        protected override object LeerOut(string texto, out string motivo) => LeerSalidas(texto, out motivo);

        protected override void CopiarSalidas()
        {
            SalidasTXT5 s = Salidas;
            M1_speed = s.M1_speed; M1_dir = s.M1_dir; M1_running = s.M1_running;
            O5 = s.O5; O6 = s.O6; O7 = s.O7; O8 = s.O8;
        }

        /// <summary>Devuelve la imagen de salidas, o null (con el motivo) si el mensaje no es válido.</summary>
        public static SalidasTXT5 LeerSalidas(string t, out string motivo)
        {
            if (!LectorOut.EsObjeto(ref t, out motivo) ||
                !LectorOut.Motor(t, "M1", out SalidaMotor m1, out motivo) ||
                !LectorOut.Bool(t, "O5", out bool o5, out motivo) || !LectorOut.Bool(t, "O6", out bool o6, out motivo) ||
                !LectorOut.Bool(t, "O7", out bool o7, out motivo) || !LectorOut.Bool(t, "O8", out bool o8, out motivo))
                return null;
            return new SalidasTXT5(m1.speed, m1.dir, m1.running, o5, o6, o7, o8);
        }
    }
}
