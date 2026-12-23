using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>
    /// Iconos de lugares fijos: ocultos hasta que el jugador pasa cerca, y para siempre después
    /// (se guarda). En modo depuración se ven todos sin marcarlos como descubiertos.
    /// </summary>
    internal static class Discovery
    {
        private const float FindRadius = 140f;
        private const int EveryMs = 1000;

        private sealed class Mark
        {
            public Blip Blip;
            public Vector3 Position;
            public string Key;
        }

        private static readonly List<Mark> Marks = new List<Mark>();
        private static readonly HashSet<string> Found = new HashSet<string>();
        private static int _next;

        /// <summary>Lo fija el arranque: verdadero si el modo depuración está encendido.</summary>
        public static System.Func<bool> Debug { get; set; } = () => false;

        public static string SaveLine => "found=" + string.Join(",", Found);

        public static void Restore(IEnumerable<string> keys)
        {
            foreach (var key in keys) Found.Add(key);
        }

        /// <summary>Un icono nuevo nace oculto si el lugar aún no se ha descubierto.</summary>
        public static void Track(Blip blip, Vector3 position)
        {
            if (blip == null) return;
            var mark = new Mark { Blip = blip, Position = position, Key = Key(position) };
            Marks.Add(mark);
            Apply(mark, Debug());
        }

        public static void Update(Vector3 player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EveryMs;
            Marks.RemoveAll(m => !m.Blip.Exists());
            bool debug = Debug();
            foreach (var mark in Marks)
            {
                if (!Found.Contains(mark.Key) && mark.Position.DistanceTo(player) < FindRadius)
                {
                    Found.Add(mark.Key);
                    UltimoRefugio.Ui.Notices.Info("Lugar descubierto: " + (string.IsNullOrEmpty(mark.Blip.Name) ? "sitio" : mark.Blip.Name));
                }
                Apply(mark, debug);
            }
        }

        public static void Clear() => Marks.Clear();

        private static void Apply(Mark mark, bool debug) =>
            Function.Call(Hash.SET_BLIP_DISPLAY, mark.Blip, debug || Found.Contains(mark.Key) ? 2 : 0);

        private static string Key(Vector3 p) => string.Format(CultureInfo.InvariantCulture, "{0}_{1}", (int)p.X, (int)p.Y);
    }
}
