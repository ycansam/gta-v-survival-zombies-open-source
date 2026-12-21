using System;
using System.Drawing;
using GTA;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Huds
{
    /// <summary>
    /// Tarjeta de conducción, abajo a la derecha, con el mismo estilo que el HUD de supervivencia:
    /// velocidad, barras de combustible, carrocería y motor, y un indicador de estado que parpadea.
    /// </summary>
    internal sealed class DrivingHud
    {
        private const float Right = 1264f, Bottom = 672f, Width = 200f, Height = 108f, Pad = 12f;
        private static readonly Color Amber = Color.FromArgb(255, 217, 164, 65);
        private static readonly Color Steel = Color.FromArgb(255, 170, 178, 190);

        /// <summary>Blindaje (0-100) de un vehículo; lo fija el arranque. Nulo o 0: no se muestra.</summary>
        public Func<Vehicle, int> ArmorOf { get; set; }

        public void Draw(Vehicle vehicle, float? fuel, float? bodyLife)
        {
            float left = Right - Width, top = Bottom - Height, x = left + Pad, w = Width - 2f * Pad;
            HudWidgets.Card(left, top, Width, Height);
            UiKit.Text(((int)(vehicle.Speed * 3.6f)).ToString(), x, top + 6f, 0.7f, UiTheme.Text, bold: true);
            UiKit.Text("km/h", x + 58f, top + 18f, 0.28f, UiTheme.Muted);
            int armor = ArmorOf == null ? 0 : ArmorOf(vehicle);
            if (armor > 0) UiKit.Text("BLINDAJE " + armor + " %", x + 92f, top + 26f, 0.28f, Steel, bold: true);
            bool blink = Game.GameTime / 400 % 2 == 0;
            string state = !vehicle.IsEngineRunning ? "MOTOR PARADO" : fuel.HasValue && fuel.Value < 15f ? "POCA GASOLINA" : null;
            if (state != null && blink) UiKit.Text(state, left + Width - Pad, top + 10f, 0.28f, HudWidgets.Warn, GTA.UI.Alignment.Right, bold: true);
            else if (state == null) HudWidgets.Icon("ic_engine", left + Width - Pad - 16f, top + 10f, 16f, Color.FromArgb(255, 110, 190, 120));
            float engine = Math.Max(0f, Math.Min(100f, vehicle.EngineHealth / 10f));
            float gas = fuel ?? 100f, body = bodyLife ?? 100f;
            HudWidgets.Meter("ic_fuel", x, top + 42f, w, gas / 100f, Amber, ((int)gas).ToString());
            HudWidgets.Meter("mi_car", x, top + 64f, w, body / 100f, Steel, ((int)body).ToString());
            HudWidgets.Meter("ic_engine", x, top + 86f, w, engine / 100f, HudWidgets.Lerp(HudWidgets.Warn, Amber, engine / 100f), ((int)engine).ToString());
        }
    }
}
