using System.Collections.Generic;
using GTA.Native;

namespace UltimoRefugio.Startup
{
    /// <summary>Movimiento arriba/abajo por una lista de filas, saltando las desactivadas.</summary>
    internal static class MenuNav
    {
        public static int Move(int selected, IReadOnlyList<bool> enabled)
        {
            int step = Pressed(GTA.Control.FrontendUp) ? -1 : Pressed(GTA.Control.FrontendDown) ? 1 : 0;
            if (step == 0 || enabled.Count == 0) return selected;
            int n = enabled.Count, at = selected;
            for (int i = 0; i < n; i++)
            {
                at = (at + step + n) % n;
                if (enabled[at]) return at;
            }
            return selected;
        }

        private static bool Pressed(GTA.Control control) =>
            Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)control);
    }
}
