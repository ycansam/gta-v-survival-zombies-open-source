using System.Drawing;
using GTA.Native;
using UltimoRefugio.Items;

namespace UltimoRefugio.Bag
{
    /// <summary>Un pictograma sencillo por categoría, dibujado con rectángulos (sin ficheros de imagen).</summary>
    internal static class ItemGlyphs
    {
        /// <summary>Carpeta de los PNG (<c>assets/icons</c> copiada junto al mod); la fija el arranque.</summary>
        public static string IconFolder { get; set; }

        private static readonly System.Collections.Generic.Dictionary<string, bool> Exists =
            new System.Collections.Generic.Dictionary<string, bool>();

        /// <summary>Icono PNG del objeto; si no hay fichero, el pictograma de su categoría.</summary>
        public static void Icon(string icon, ItemCategory category, float x, float y, float size, Color ink, int alpha = 255)
        {
            if (alpha <= 0) return;
            string path = icon == null || IconFolder == null ? null : System.IO.Path.Combine(IconFolder, icon + ".png");
            if (path != null)
            {
                if (!Exists.TryGetValue(path, out bool found)) Exists[path] = found = System.IO.File.Exists(path);
                if (found && UltimoRefugio.Diagnostics.Switches.On("hud_imagenes") && !UltimoRefugio.Ui.UiKit.IsOccluded(x, y, size, size))
                {
                    var sprite = new GTA.UI.CustomSprite(path, new SizeF(size, size), new PointF(x, y));
                    if (alpha < 255) sprite.Color = Color.FromArgb(alpha, 255, 255, 255);
                    sprite.Draw();
                    return;
                }
            }
            Draw(category, x, y, size, alpha < 255 ? Color.FromArgb(ink.A * alpha / 255, ink) : ink);
        }

        public static void Rect(float x, float y, float w, float h, Color c) =>
            Function.Call(Hash.DRAW_RECT, (x + w / 2f) / 1280f, (y + h / 2f) / 720f, w / 1280f, h / 720f, c.R, c.G, c.B, c.A);

        /// <summary>Dibuja el icono dentro de una casilla de <paramref name="size"/> píxeles.</summary>
        public static void Draw(ItemCategory category, float x, float y, float size, Color ink)
        {
            float u = size / 16f;
            void R(float rx, float ry, float rw, float rh) => Rect(x + rx * u, y + ry * u, rw * u, rh * u, ink);
            switch (category)
            {
                case ItemCategory.Weapon: R(2, 6, 11, 3); R(4, 9, 3, 5); R(11, 4, 2, 2); break;
                case ItemCategory.Ammo: R(4, 4, 3, 9); R(9, 4, 3, 9); R(4, 2, 3, 2); R(9, 2, 3, 2); break;
                case ItemCategory.Attachment: R(3, 7, 10, 3); R(6, 4, 4, 3); R(11, 10, 2, 3); break;
                case ItemCategory.Clothing: R(2, 3, 12, 4); R(4, 7, 8, 7); break;
                case ItemCategory.Backpack: R(4, 3, 8, 11); R(5, 1, 6, 2); R(6, 9, 4, 3); break;
                case ItemCategory.Medicine: R(7, 3, 2, 10); R(3, 7, 10, 2); break;
                case ItemCategory.Food: R(3, 6, 10, 7); R(5, 3, 6, 3); break;
                case ItemCategory.Drink: R(5, 2, 6, 3); R(4, 5, 8, 9); break;
                case ItemCategory.Fuel: R(3, 5, 9, 9); R(10, 2, 3, 4); R(11, 7, 3, 2); break;
                case ItemCategory.Tool: R(7, 2, 3, 11); R(4, 2, 9, 3); break;
                case ItemCategory.Building: R(2, 4, 12, 3); R(2, 9, 12, 3); break;
                case ItemCategory.Scrap: R(3, 8, 5, 5); R(8, 4, 5, 5); R(8, 10, 4, 3); break;
                case ItemCategory.Mechanical: R(4, 4, 8, 8); R(7, 1, 2, 3); R(7, 12, 2, 3); R(1, 7, 3, 2); R(12, 7, 3, 2); break;
                case ItemCategory.Electronic: R(3, 4, 10, 8); R(5, 6, 2, 2); R(9, 8, 2, 2); break;
                case ItemCategory.Gear: R(7, 2, 2, 12); R(2, 7, 12, 2); R(5, 5, 6, 6); break;
                default: R(5, 2, 6, 3); R(3, 5, 10, 9); break;
            }
        }
    }
}
