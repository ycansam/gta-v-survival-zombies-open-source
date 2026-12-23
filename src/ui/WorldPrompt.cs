using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace UltimoRefugio.Ui
{
    /// <summary>Aviso de acción flotando sobre el objeto, el personaje o el sitio al que se refiere, con la tecla en una etiqueta.</summary>
    internal static class WorldPrompt
    {
        private const string Token = "~INPUT_CONTEXT~";

        /// <param name="progress">Si no es nulo, el aviso es de mantener: «Mantener [tecla] texto» con una barra que se llena (0 a 1).</param>
        /// <param name="keyLabel">Tecla concreta a mostrar en vez de la de actuar (p. ej. «G»).</param>
        public static void Show(string text, Vector3 at, float? progress = null, string keyLabel = null)
        {
            if (string.IsNullOrEmpty(text) || UiModal.Active) return;
            if (!UiKit.Project(at, out float sx, out float sy)) return;
            string action = text.Replace("Pulsa " + Token + " para ", "").Replace(Token, InputGlyphs.Interact);
            string lead = progress.HasValue ? "Mantener" : null;
            if (lead == null && action.Length > 0) action = char.ToUpperInvariant(action[0]) + action.Substring(1);
            string key = keyLabel ?? InputGlyphs.Interact;
            string icon = keyLabel != null ? null : InputGlyphs.InteractIcon;
            float keyWidth = icon != null ? 26f : 14f + key.Length * 8f, leadWidth = lead == null ? 0f : lead.Length * 8.2f + 8f, width = keyWidth + 34f + leadWidth + action.Length * 8.2f, left = sx - width / 2f, top = sy - 16f;
            UiKit.Rect(left - 2f, top - 2f, width + 4f, 36f, Color.FromArgb(60, 0, 0, 0));
            UiKit.Rect(left, top, width, 32f, UiTheme.Panel);
            if (progress.HasValue) UiKit.Bar(left, top + 28f, width, 4f, progress.Value, UiTheme.Accent);
            else UiKit.Rect(left, top + 30f, width, 2f, UiTheme.Accent);
            float k = left + 6f + leadWidth;
            if (lead != null) UiKit.Text(lead, left + 10f, top + 8f, 0.34f, UiTheme.Text);
            UiKit.Rect(k, top + 5f, keyWidth, 22f, UiTheme.Accent);
            if (icon == null || !UiKit.Sprite(icon, k + (keyWidth - 22f) / 2f, top + 5f, 22f, 22f, UiTheme.Ink))
                UiKit.Text(key, k + keyWidth / 2f, top + 7f, 0.34f, UiTheme.Ink, Alignment.Center, true);
            UiKit.Text(action, k + keyWidth + 10f, top + 8f, 0.34f, UiTheme.Text);
        }
    }
}
