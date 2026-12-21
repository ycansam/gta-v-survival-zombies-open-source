using GTA;

namespace UltimoRefugio.Ui
{
    /// <summary>
    /// Tira pequeña y siempre visible con los controles del momento (a pie o en vehículo) del dispositivo que se esté usando:
    /// teclado o mando. Va abajo, a la derecha del minimapa.
    /// </summary>
    internal static class ControlsStrip
    {
        private const float X = 300f, Y = 698f;

        private struct Entry
        {
            public string Key, Action, Icon;
            public Entry(string key, string action, string icon = null) { Key = key; Action = action; Icon = icon; }
        }

        private static readonly Entry[] KeyboardFoot =
        {
            new Entry("E", "Actuar"), new Entry("I", "Mochila"), new Entry("H", "Menú"),
            new Entry("B / N", "Refugio"), new Entry("F5", "Guardar"),
        };

        private static readonly Entry[] KeyboardCar =
        {
            new Entry("L", "Faros"), new Entry("Z", "Motor"), new Entry("I", "Mochila"), new Entry("H", "Menú"), new Entry("F5", "Guardar"),
        };

        private static readonly Entry[] PadFoot =
        {
            new Entry("", "Actuar (mantener: refugio)", "dpad_right"), new Entry("", "Mochila", "dpad_down"), new Entry("", "Menú", "dpad_up"),
        };

        private static readonly Entry[] PadCar =
        {
            new Entry("", "Faros (mantener: motor)", "dpad_right"), new Entry("", "Mochila", "dpad_down"), new Entry("", "Menú", "dpad_up"),
        };

        public static void Draw(Ped player)
        {
            bool car = player.IsInVehicle();
            var entries = InputGlyphs.Pad ? (car ? PadCar : PadFoot) : (car ? KeyboardCar : KeyboardFoot);
            float x = X;
            foreach (var e in entries) x += UiKit.Hint(e.Key, e.Action, x, Y, e.Icon);
        }
    }
}
