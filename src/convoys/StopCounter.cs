using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.UI;

namespace UltimoRefugio.Convoys
{
    /// <summary>Cuenta atrás sobre un camión parado cuando el jugador está cerca.</summary>
    internal static class StopCounter
    {
        private const float Range = 70f;

        public static void Draw(Entity player, IEnumerable<Convoy> convoys)
        {
            foreach (var convoy in convoys)
            {
                if (convoy.Body == null || !convoy.Stopped || convoy.Body.Position.DistanceTo(player.Position) > Range) continue;
                var spot = convoy.Body.Position + new GTA.Math.Vector3(0f, 0f, 4.5f);
                var point = Screen.WorldToScreen(spot);
                if (point == PointF.Empty || point.X < 0 || point.X > 1280 || point.Y < 0 || point.Y > 720) continue;
                int seconds = (int)Math.Ceiling(convoy.StopLeftMs / 1000f);
                string what = convoy.Stop == Convoy.Phase.Unloading ? "Descargando" : "Cargando";
                string line = $"{convoy.Cargo.Name}: {what} {seconds} s";
                new TextElement(line, new PointF(point.X, point.Y), 0.4f, Color.White, GTA.UI.Font.ChaletLondon, Alignment.Center, false, true).Draw();
                if (convoy.Stop == Convoy.Phase.Loading && convoy.Stock > 0 && convoy.Cargo.Stall != null)
                    new TextElement("E: comerciar", new PointF(point.X, point.Y + 22f), 0.3f, Color.FromArgb(255, 230, 200, 120),
                        GTA.UI.Font.ChaletLondon, Alignment.Center, false, true).Draw();
            }
        }
    }
}
