using System;
using System.Linq;
using UltimoRefugio.Menus;

namespace UltimoRefugio.FirstPerson
{
    /// <summary>Página de opciones de primera persona: arriba y abajo elige, izquierda y derecha cambia.</summary>
    internal sealed class FirstPersonMenu
    {
        private sealed class Option
        {
            public string Label;
            public Func<string> Value;
            public Action<int> Change;
        }

        private static readonly string[] Mounts = { "Cabeza", "Mano", "Pecho" };
        private static readonly string[] Tones = { "Fría", "Neutra", "Cálida" };
        private static readonly string[] Footer =
        {
            "Izquierda / derecha: cambiar. Atrás: volver.",
            "Campo de visión y sensibilidad: Ajustes del juego > Cámara.",
        };

        private readonly Panel _panel = new Panel();
        private readonly SettingsStore _store;
        private readonly Option[] _options;

        public FirstPersonMenu(SettingsStore store)
        {
            _store = store;
            var v = store.Values;
            _options = new[]
            {
                new Option { Label = "Perfil", Value = () => "◄ estable · inmersivo ►", Change = d => { if (d < 0) v.Stable(); else v.Immersive(); } },
                Toggle("Primera persona mejorada", () => v.Enabled, on => v.Enabled = on),
                Level("Cabeceo al andar", () => v.HeadBob, x => v.HeadBob = x, 2f),
                Level("Pulso del arma", () => v.Sway, x => v.Sway = x, 2f),
                Level("Sacudidas", () => v.Shakes, x => v.Shakes = x, 2f),
                Level("Respiración", () => v.Breath, x => v.Breath = x, 2f),
                Level("Efectos de heridas", () => v.Injury, x => v.Injury = x, 2f),
                Level("Inclinación en vehículo", () => v.Lean, x => v.Lean = x, 2f),
                Level("Vibración del vehículo", () => v.Vehicle, x => v.Vehicle = x, 2f),
                Level("Suavizado", () => v.Smoothing, x => v.Smoothing = x, 1f),
                Level("Sonidos del cuerpo", () => v.Sound, x => v.Sound = x, 1f),
                Toggle("Gestos con las manos", () => v.Gestures, on => v.Gestures = on),
                Toggle("Andar según tu estado", () => v.MovementStates, on => v.MovementStates = on),
                Choice("Linterna", Mounts, () => v.TorchMount, i => v.TorchMount = i),
                Choice("Tono de la luz", Tones, () => v.TorchTone, i => v.TorchTone = i),
                Level("Potencia de la luz", () => v.TorchPower, x => v.TorchPower = x, 2f),
            };
        }

        public void Open() => _panel.Reset();

        /// <summary>Dibuja y atiende la entrada; falso al pedir volver.</summary>
        public bool Update()
        {
            int change = _panel.Navigate(_options.Length);
            if (change == 0 && Panel.Accepted) change = 1;
            if (change != 0)
            {
                _options[_panel.Selected].Change(change);
                _store.Save();
            }
            _panel.Draw("Primera persona", _options.Select(o => o.Label + ":  " + o.Value()).ToArray(), Footer);
            return !Panel.Cancelled;
        }

        private static Option Toggle(string label, Func<bool> get, Action<bool> set) =>
            new Option { Label = label, Value = () => get() ? "Sí" : "No", Change = d => set(!get()) };

        private static Option Level(string label, Func<float> get, Action<float> set, float max) => new Option
        {
            Label = label,
            Value = () => get() <= 0f ? "Apagado" : $"{get() * 100f:0} %",
            Change = d => set(Math.Max(0f, Math.Min(max, (float)Math.Round((get() + d * 0.25f) * 4f) / 4f))),
        };

        private static Option Choice(string label, string[] names, Func<int> get, Action<int> set) => new Option
        {
            Label = label,
            Value = () => names[Math.Max(0, Math.Min(names.Length - 1, get()))],
            Change = d => set((get() + d + names.Length) % names.Length),
        };
    }
}
