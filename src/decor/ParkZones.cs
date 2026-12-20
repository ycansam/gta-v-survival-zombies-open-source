using System;

namespace UltimoRefugio.Decor
{
    /// <summary>Parques y plazas donde la flora es abundante. Coordenadas aproximadas, sin verificar: editar aquí.</summary>
    internal static class ParkZones
    {
        private static readonly (string Name, float X, float Y, float Radius)[] Table =
        {
            ("Mirror Park", 1100f, -640f, 120f),
            ("Legion Square", 195f, -935f, 50f),
            ("Vespucci Canals", -1050f, -1000f, 150f),
            ("Del Perro", -1450f, -650f, 120f),
            ("Pacific Bluffs", -2150f, -350f, 150f),
            ("Davis/Grove", 100f, -1900f, 150f),
            ("Rancho", 400f, -1850f, 150f),
            ("Little Seoul", -700f, -900f, 150f),
            ("Rockford Hills", -800f, -150f, 180f),
            ("Vinewood", 300f, 200f, 200f),
            ("Pillbox/Downtown", 200f, -750f, 200f),
        };

        /// <summary>El punto cae dentro de algún parque (con un margen).</summary>
        public static bool Contains(float x, float y, float margin = 0f)
        {
            foreach (var p in Table)
            {
                float dx = p.X - x, dy = p.Y - y, r = p.Radius + margin;
                if (dx * dx + dy * dy < r * r) return true;
            }
            return false;
        }
    }
}
