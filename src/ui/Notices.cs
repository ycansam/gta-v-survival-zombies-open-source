using GTA;
using GTA.UI;
using UltimoRefugio.Actions;

namespace UltimoRefugio.Ui
{
    /// <summary>Avisos del mod: información, éxito, advertencia y error, con etiqueta además de color y sin repetidos.</summary>
    internal static class Notices
    {
        private static readonly NoticeFilter Filter = new NoticeFilter();

        public static void Info(string text) => Post("", text);

        public static void Good(string text) => Post("~g~[OK]~s~ ", text);

        public static void Warn(string text) => Post("~y~[!]~s~ ", text);

        public static void Fail(string text) => Post("~r~[X]~s~ ", text);

        /// <summary>Estado momentáneo (encender, apagar, cambiar): una sola línea abajo que sustituye a la anterior, sin apilar.</summary>
        public static void Status(string text, int ms = 2000) => Screen.ShowSubtitle(text, ms);

        /// <summary>Instrucción que dura mientras se llama cada fotograma; admite ~INPUT_…~.</summary>
        public static void Hint(string text) => Screen.ShowHelpTextThisFrame(text);

        private static void Post(string tag, string text)
        {
            if (Filter.Allow(text, Game.GameTime)) Notification.Show(tag + text);
        }
    }
}
