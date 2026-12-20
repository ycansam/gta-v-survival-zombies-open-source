using System;

namespace UltimoRefugio.Convoys
{
    /// <summary>La huella de un muelle: camión, remolque y escolta en fila, más el círculo de los puestos de guardia.</summary>
    internal static class DockGeometry
    {
        public const float Back = 55f, Front = 65f, Half = 4f, Guard = 9f;

        /// <summary>Distancia del punto a la huella (0 dentro).</summary>
        public static float Gap(Dock dock, float px, float py)
        {
            var forward = dock.Forward;
            float dx = px - dock.x, dy = py - dock.y;
            float along = dx * forward.X + dy * forward.Y;
            float side = Math.Abs(dx * forward.Y - dy * forward.X);
            float ea = Math.Max(Math.Max(-Back - along, along - Front), 0f), es = Math.Max(side - Half, 0f);
            float rect = (float)Math.Sqrt(ea * ea + es * es);
            float cx = px - (dock.x - forward.X * 5f), cy = py - (dock.y - forward.Y * 5f);
            float disc = Math.Max(0f, (float)Math.Sqrt(cx * cx + cy * cy) - Guard);
            return Math.Min(rect, disc);
        }

        public static float Heading(float ax, float ay, float bx, float by) =>
            (float)(Math.Atan2(-(bx - ax), by - ay) * 180.0 / Math.PI);

        public static float Delta(float a, float b) => Math.Abs((a - b + 540f) % 360f - 180f);
    }
}
