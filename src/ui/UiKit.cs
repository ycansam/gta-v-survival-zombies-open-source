using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Native;
using GTA.UI;

namespace UltimoRefugio.Ui
{
    /// <summary>
    /// Piezas de dibujo comunes (panel, casilla, texto, etiqueta de tecla, barra) sobre un lienzo de 1280x720.
    /// Las casillas y el maniquí son imágenes (<c>assets/ui</c>) teñidas por código; lo demás, rectángulos y texto.
    /// </summary>
    internal static class UiKit
    {
        /// <summary>Carpeta de los PNG de la interfaz; la fija el arranque.</summary>
        public static string Folder { get; set; }

        private static int WarmUpMs => UltimoRefugio.Diagnostics.Switches.Opt("hud_calentamiento") ? 8000 : 0;
        private static int _firstUse, _lastLoadFrame;

        private static readonly Dictionary<string, CustomSprite> Sprites = new Dictionary<string, CustomSprite>();
        private static readonly Dictionary<string, bool> Found = new Dictionary<string, bool>();

        /// <summary>Capas de dibujo del script: lo normal en la base y los desplegables en la más alta, por encima de todo.</summary>
        public const int BaseLayer = 1, OverlayLayer = 7;

        /// <summary>
        /// Zona ocupada por un desplegable abierto. Las imágenes (CustomSprite) se pintan siempre por encima de los rectángulos
        /// y el texto nativos, así que las que solapan esta zona no se dibujan (quien llama usa su alternativa de rectángulos).
        /// </summary>
        public static RectangleF Occluder { get; set; } = RectangleF.Empty;

        public static bool IsOccluded(float x, float y, float w, float h) =>
            !Occluder.IsEmpty && Occluder.IntersectsWith(new RectangleF(x, y, w, h));

        public static void Layer(int order)
        {
            if (UltimoRefugio.Diagnostics.Switches.On("desplegable_al_frente")) Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, order);
        }

        public static void Rect(float x, float y, float w, float h, Color c) =>
            Function.Call(Hash.DRAW_RECT, (x + w / 2f) / 1280f, (y + h / 2f) / 720f, w / 1280f, h / 720f, c.R, c.G, c.B, c.A);

        /// <summary>Imagen de la carpeta de la interfaz, teñida; devuelve falso si falta el fichero.</summary>
        public static bool Sprite(string name, float x, float y, float w, float h, Color tint)
        {
            if (string.IsNullOrEmpty(Folder) || !UltimoRefugio.Diagnostics.Switches.On("hud_imagenes")) return false;
            if (IsOccluded(x, y, w, h)) return false;
            if (!Sprites.TryGetValue(name, out var sprite))
            {
                string path = System.IO.Path.Combine(Folder, name + ".png");
                if (!Found.TryGetValue(path, out bool ok)) Found[path] = ok = System.IO.File.Exists(path);
                if (!ok) return false;
                // Cargar las 15 imágenes del HUD de golpe, en los primeros fotogramas tras cargar la partida, coincidía con los cierres del juego
                // en el hilo de dibujado (0,5-1,3 s después en cuatro de cuatro rastros): se espera unos segundos y se carga una por fotograma;
                // mientras tanto quien llama dibuja rectángulos.
                if (_firstUse == 0) _firstUse = Game.GameTime;
                if (Game.GameTime - _firstUse < WarmUpMs || _lastLoadFrame == Game.FrameCount) return false;
                _lastLoadFrame = Game.FrameCount;
                UltimoRefugio.Diagnostics.Breadcrumb.Step("cargar imagen de interfaz " + name);
                Sprites[name] = sprite = new CustomSprite(path, new SizeF(w, h), new PointF(x, y));
            }
            sprite.Position = new PointF(x, y);
            sprite.Size = new SizeF(w, h);
            sprite.Color = tint;
            sprite.Draw();
            return true;
        }

        public static void Text(string text, float x, float y, float scale, Color color,
            Alignment alignment = Alignment.Left, bool bold = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            // El dibujado de texto de SHVDN enumera una lista compartida; si otro script dibuja a la vez lanza
            // InvalidOperationException ("Colección modificada") y eso paraba todo el mod (error.txt, 15/12 y 21/12).
            // Perder un texto un fotograma no importa: se ignora ese fallo.
            try
            {
                new TextElement(text, new PointF(x, y), scale, color, bold ? GTA.UI.Font.ChaletComprimeCologne : GTA.UI.Font.ChaletLondon,
                    alignment, true, false).Draw();
            }
            catch (System.InvalidOperationException) { }
        }

        /// <summary>Panel con sombra, cabecera con título y subtítulo a la derecha, y un filete de acento.</summary>
        public static void Panel(float x, float y, float w, float h, string title, string right = null)
        {
            for (int i = 3; i >= 1; i--) Rect(x - i * 2f, y - i * 2f + 6f, w + i * 4f, h + i * 4f, Color.FromArgb(24, 0, 0, 0));
            Rect(x, y, w, h, UiTheme.Panel);
            Rect(x, y, w, 48f, UiTheme.Panel2);
            Rect(x, y + 48f, w, 1f, UiTheme.Line);
            Rect(x, y + 47f, 96f, 3f, UiTheme.Accent);
            Text(title, x + 20f, y + 10f, 0.62f, UiTheme.Text, bold: true);
            if (right != null) Text(right, x + w - 20f, y + 15f, 0.38f, UiTheme.Muted, Alignment.Right);
        }

        /// <summary>Caja secundaria (detalle, bloque de equipo) con un título pequeño.</summary>
        public static void Box(float x, float y, float w, float h, string title)
        {
            Rect(x, y, w, h, UiTheme.Panel2);
            Rect(x, y, w, 1f, UiTheme.Line);
            if (title != null) Text(title.ToUpperInvariant(), x + 12f, y + 8f, 0.3f, UiTheme.Muted);
        }

        /// <summary>Casilla redondeada: <paramref name="rarity"/> tiñe el borde; seleccionada, resplandor ámbar.</summary>
        public static void Slot(float x, float y, float size, bool selected, bool lifted, Color? rarity, bool empty)
        {
            if (selected) Sprite("glow", x - 14f, y - 14f, size + 28f, size + 28f, Color.FromArgb(170, UiTheme.Accent));
            if (!Sprite("slot", x, y, size, size, empty ? UiTheme.SlotEmpty : UiTheme.Slot)) Rect(x, y, size, size, UiTheme.Slot);
            var ring = selected ? UiTheme.Accent : lifted ? UiTheme.Lifted : rarity.HasValue ? Color.FromArgb(230, rarity.Value) : Color.FromArgb(120, UiTheme.Line);
            Sprite("ring", x, y, size, size, ring);
        }

        /// <summary>Etiqueta de tecla y su acción; devuelve el ancho usado para encadenarlas.</summary>
        public static float Hint(string key, string action, float x, float y, string icon = null)
        {
            if (icon != null && Sprite(icon, x, y, 22f, 22f, UiTheme.Accent))
            {
                Text(action, x + 22f + 8f, y + 3f, 0.3f, UiTheme.Muted);
                return 22f + 8f + action.Length * 6.6f + 22f;
            }
            float keyWidth = 14f + key.Length * 7.5f;
            Rect(x, y, keyWidth, 22f, UiTheme.Line);
            Rect(x, y + 20f, keyWidth, 2f, Color.FromArgb(110, 0, 0, 0));
            Text(key, x + keyWidth / 2f, y + 3f, 0.3f, UiTheme.Text, Alignment.Center);
            Text(action, x + keyWidth + 8f, y + 3f, 0.3f, UiTheme.Muted);
            return keyWidth + 8f + action.Length * 6.6f + 22f;
        }

        public static void Bar(float x, float y, float w, float h, float fraction, Color fill)
        {
            Rect(x, y, w, h, Color.FromArgb(200, 12, 14, 18));
            Rect(x, y, w * System.Math.Max(0f, System.Math.Min(1f, fraction)), h, fill);
        }
    }
}
