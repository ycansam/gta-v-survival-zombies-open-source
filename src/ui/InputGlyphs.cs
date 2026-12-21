using GTA;

namespace UltimoRefugio.Ui
{
    /// <summary>Nombre de cada acción según el último dispositivo usado: teclado y ratón o mando.</summary>
    internal static class InputGlyphs
    {
        public static bool Pad => Game.LastInputMethod == InputMethod.GamePad;

        public static string Interact => Pad ? "Cruceta der." : "E";
        public static string InteractIcon => Pad ? "dpad_right" : null;
        public static string HelpIcon => Pad ? "dpad_up" : null;
        public static string Accept => Pad ? "A" : "Intro";
        public static string Cancel => Pad ? "B" : "Retroceso";
        public static string Drop => Pad ? "X" : "Espacio";
        public static string Split => Pad ? "Y" : "Tab";
        public static string Move => Pad ? "LB" : "Q";
        public static string Navigate => Pad ? "Cruceta" : "Flechas";
        public static string Backpack => Pad ? "Cruceta abajo" : "I";
        public static string Help => Pad ? "Cruceta arriba" : "H";
    }
}
