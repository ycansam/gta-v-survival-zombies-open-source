using System.Globalization;
using GTA.Math;

namespace UltimoRefugio.Events.Rescue
{
    internal enum RescuePhase { None, Calling, Escorting }

    /// <summary>Lo que hay que recordar del socorro en marcha, y cómo se escribe en la partida.</summary>
    internal sealed class RescueState
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public RescuePhase Phase;
        /// <summary>Dónde está (o estaba la última vez) quien pide ayuda.</summary>
        public Vector3 Place;
        public Vector3 Destination;
        public string Shelter = "";
        /// <summary>Segundos que quedan para llegar mientras solo está la llamada.</summary>
        public int Seconds;

        public string Write() => Phase == RescuePhase.None ? "" : string.Format(Invariant, "{0};{1};{2};{3};{4};{5};{6};{7};{8}",
            (int)Phase, Place.X, Place.Y, Place.Z, Destination.X, Destination.Y, Destination.Z, Seconds, Shelter);

        public static RescueState Read(string entry)
        {
            var p = entry.Split(';');
            if (p.Length != 9 || !int.TryParse(p[0], out int phase) || phase < 1 || phase > 2
                || !int.TryParse(p[7], out int seconds)) return null;
            var n = new float[6];
            for (int i = 0; i < 6; i++)
                if (!float.TryParse(p[i + 1], NumberStyles.Float, Invariant, out n[i])) return null;
            return new RescueState
            {
                Phase = (RescuePhase)phase,
                Place = new Vector3(n[0], n[1], n[2]),
                Destination = new Vector3(n[3], n[4], n[5]),
                Seconds = seconds,
                Shelter = p[8],
            };
        }
    }
}
