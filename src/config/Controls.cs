using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using UltimoRefugio.Actions;
using Pad = GTA.Control;

namespace UltimoRefugio.Config
{
    /// <summary>
    /// Todas las teclas y botones que usa el mod. Las acciones se declaran en <see cref="KeyBindings"/> y se pueden cambiar
    /// en scripts/UltimoRefugio/teclas.ini (Insert lo vuelve a leer). Los menús usan los controles Frontend del juego.
    /// </summary>
    internal static class Controls
    {
        public static KeyBindings Bindings { get; private set; } = new KeyBindings();

        private static readonly Dictionary<string, Pad> PadDefaults = new Dictionary<string, Pad>
        {
            ["mando_actuar"] = Pad.Context,             // cruceta derecha; mantener = refugio
            ["mando_mochila"] = Pad.FrontendDown,       // cruceta abajo
            ["mando_faros"] = Pad.VehicleHeadlight,     // cruceta derecha, en vehículo (mantener: motor)
            ["mando_linterna"] = Pad.FrontendLeft,      // cruceta izquierda
            ["mando_menu"] = Pad.Phone,                 // cruceta arriba (el móvil queda anulado)
        };

        private static Dictionary<string, Pad> _pad = new Dictionary<string, Pad>(PadDefaults);

        /// <summary>Lee teclas.ini (lo crea si falta); devuelve lo que no se ha podido aplicar.</summary>
        public static List<string> Read(string folder)
        {
            string path = Path.Combine(folder, "teclas.ini");
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(folder);
                File.WriteAllLines(path, new[] { "# Teclas de Último Refugio. Cambia lo que quieras y pulsa Insert en el juego." }
                    .Concat(KeyBindings.Defaults.Select(d => d.Name + "=" + d.Default))
                    .Concat(new[] { "# Botones del mando (nombres de control de GTA)." })
                    .Concat(PadDefaults.Select(p => p.Key + "=" + p.Value)));
            }
            var lines = File.ReadAllLines(path);
            Bindings = KeyBindings.Parse(lines);
            var problems = Bindings.Problems.ToList();
            _pad = new Dictionary<string, Pad>(PadDefaults);
            foreach (var parts in lines.Select(l => l.Trim().Split(new[] { '=' }, 2)).Where(p => p.Length == 2 && p[0].StartsWith("mando_")))
            {
                string name = parts[0].Trim();
                if (!PadDefaults.ContainsKey(name) || !Enum.TryParse(parts[1].Trim(), true, out Pad control) || !Enum.IsDefined(typeof(Pad), control))
                    problems.Add("botón no válido: " + name);
                // Actuar y faros comparten botón a propósito (a pie / en vehículo).
                else if (_pad.Any(p => p.Key != name && p.Value == control && !(Shared(p.Key) && Shared(name))))
                    problems.Add($"botón repetido: {name} se queda en {PadDefaults[name]}");
                else _pad[name] = control;
            }
            return problems;
        }

        private static bool Shared(string name) => name == "mando_actuar" || name == "mando_faros";

        /// <summary>Nombre corto de una tecla para mostrarla en la interfaz.</summary>
        public static string Name(Keys key)
        {
            switch (key)
            {
                case Keys.PageUp: return "RePág";
                case Keys.PageDown: return "AvPág";
                case Keys.OemPeriod: return ".";
                case Keys.Return: return "Intro";
                case Keys.Back: return "Retroceso";
                case Keys.Space: return "Espacio";
                default: return key.ToString();
            }
        }

        // Teclado
        public static Keys Interact => Bindings.Of(ActionId.Interact);
        public static Keys PlaceRefuge => Bindings.Of(ActionId.PlaceRefuge);
        public static Keys UpgradeRefuge => Bindings.Of(ActionId.UpgradeRefuge);
        public static Keys Menu => Bindings.Of(ActionId.Menu);
        public static Keys Backpack => Bindings.Of(ActionId.Backpack);
        /// <summary>Registro de misiones (con mando, desde el menú).</summary>
        public static Keys Journal => Bindings.Of(ActionId.Journal);
        public static Keys Save => Bindings.Of(ActionId.Save);
        public static Keys Headlights => Bindings.Of(ActionId.Headlights);
        /// <summary>Encender o apagar la linterna (solo si se tiene).</summary>
        public static Keys Flashlight => Bindings.Of(ActionId.Flashlight);
        public static Keys Repair => Bindings.Of(ActionId.Repair);
        /// <summary>Apagar y encender el motor del vehículo que conduces.</summary>
        public static Keys Engine => Bindings.Of(ActionId.Engine);
        /// <summary>Mantener junto a un vehículo, a pie, para hacerlo propio.</summary>
        public static Keys ClaimCar => Bindings.Of(ActionId.ClaimCar);
        /// <summary>Mantener junto al perro en el refugio (teclado) para llamarlo; con mando, mantener la cruceta derecha.</summary>
        public static Keys DogCall => Bindings.Of(ActionId.DogCall);
        public static Keys DogLook => Bindings.Of(ActionId.DogLook);
        public static Keys Load => Bindings.Of(ActionId.Load);
        public static Keys Toggle => Bindings.Of(ActionId.Toggle);
        public static Keys NightFilter => Bindings.Of(ActionId.NightFilter);
        public static Keys Debug => Bindings.Of(ActionId.Debug);
        public static Keys RaiseTents => Bindings.Of(ActionId.RaiseTents);
        public static Keys LowerTents => Bindings.Of(ActionId.LowerTents);
        // F4 (consola) e Insert (recargar) están cogidas por ScriptHookVDotNet.ini.

        // Mando
        public static Pad PadInteract => _pad["mando_actuar"];
        public static Pad PadBag => _pad["mando_mochila"];
        public static Pad PadHeadlights => _pad["mando_faros"];
        public const Pad PadEngine = Pad.Duck;                 // en desuso: el motor va en mantener la cruceta de los faros
        public static Pad PadFlashlight => _pad["mando_linterna"];
        public static Pad PadMenu => _pad["mando_menu"];

        /// <summary>Nombre del botón para la interfaz: el de serie en cristiano, otro con el nombre del control.</summary>
        public static string PadName(Pad control) =>
            control == Pad.Context || control == Pad.VehicleHeadlight ? "Cruceta der." : control == Pad.FrontendDown ? "Cruceta abajo"
            : control == Pad.FrontendLeft ? "Cruceta izq." : control == Pad.Phone ? "Cruceta arriba" : control.ToString();
    }
}
