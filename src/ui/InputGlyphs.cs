using GTA;
using UltimoRefugio.Config;

namespace UltimoRefugio.Ui
{
    /// <summary>Nombre de cada acción según el último dispositivo usado: teclado y ratón o mando.</summary>
    internal static class InputGlyphs
    {
        public static bool Pad => Game.LastInputMethod == InputMethod.GamePad;

        public static string Interact => Pad ? Controls.PadName(Controls.PadInteract) : Controls.Name(Controls.Interact);
        public static string InteractIcon => Pad && Controls.PadInteract == GTA.Control.Context ? "dpad_right" : null;
        public static string HelpIcon => Pad ? "dpad_up" : null;
        public static string Accept => Pad ? "A" : "Intro";
        public static string Cancel => Pad ? "B" : "Retroceso";
        public static string Drop => Pad ? "X" : "Espacio";
        public static string Split => Pad ? "Y" : "Tab";
        public static string Move => Pad ? "LB" : "Q";
        public static string Filter => Pad ? "RB" : "E";
        public static string Sort => Pad ? "RT" : "RePág";
        public static string Navigate => Pad ? "Cruceta" : "Flechas";
        public static string Backpack => Pad ? Controls.PadName(Controls.PadBag) : Controls.Name(Controls.Backpack);
        public static string Help => Pad ? Controls.PadName(Controls.PadMenu) : Controls.Name(Controls.Menu);
    }
}
