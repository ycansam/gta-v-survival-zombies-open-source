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
                if (!Ui.UiKit.Project(spot, out float x, out float y)) continue;
                int seconds = (int)Math.Ceiling(convoy.StopLeftMs / 1000f);
                string what = convoy.Stop == Convoy.Phase.Unloading ? "Descargando" : "Cargando";
                string line = $"{convoy.Cargo.Name}: {what} {seconds} s";
                Ui.UiKit.Text(line, x, y, 0.4f, Ui.UiTheme.Text, Alignment.Center);
                if (convoy.Stop == Convoy.Phase.Loading && convoy.Stock > 0 && convoy.Cargo.Stall != null)
                    Ui.UiKit.Text(Ui.InputGlyphs.Interact + ": comerciar", x, y + 22f, 0.3f, Ui.UiTheme.Accent, Alignment.Center);
            }
        }
    }
}
