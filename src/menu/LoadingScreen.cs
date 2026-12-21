using System;
using System.Drawing;
using GTA;
using GTA.Native;
using GTA.UI;

namespace UltimoRefugio.Menus
{
    /// <summary>Dibujo de la pantalla de carga, sobre el fundido en negro.</summary>
    internal sealed class LoadingScreen
    {
        private const int TipMs = 4000;
        private static readonly string[] Tips =
        {
            "Los disparos atraen a todo lo que anda cerca.",
            "El agua se acaba antes que la comida.",
            "Registra los cadáveres y los coches abandonados.",
            "Con un médico en el grupo, curarte en el refugio es gratis.",
            "Quema los nidos: dan comida, medicinas y moral.",
            "No golpees a un militar si no puedes dejarlo atrás.",
            "Las armas de verdad están en comisarías y bases.",
            "Sin gasolina, el coche es solo una jaula.",
        };

        private const string Picture = "scripts/UltimoRefugio/pantalla-de-carga.png";
        private CustomSprite _picture;
        private bool _tried;

        // La ilustración a pantalla completa; si falta el archivo, se queda la pantalla dibujada.
        private bool DrawPicture(float progress)
        {
            if (!_tried)
            {
                _tried = true;
                if (UltimoRefugio.Diagnostics.Switches.On("hud_imagenes") && System.IO.File.Exists(Picture)) { UltimoRefugio.Diagnostics.Breadcrumb.Step("crear imagen de pantalla de carga"); _picture = new CustomSprite(Picture, new SizeF(1138f, 640f), new PointF(71f, 0f)); }
            }
            if (_picture == null) return false;
            Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 7);
            Rect(0f, 0f, 1280f, 720f, Color.Black);
            _picture.Draw();
            // La ilustración se dibuja por encima de todo lo demás: ocupa la parte alta y el cargador va en la franja de abajo, sin solaparse.
            Rect(0f, 640f, 1280f, 80f, Color.FromArgb(215, 6, 6, 8));
            Rect(0f, 640f, 1280f, 2f, Color.FromArgb(220, 200, 40, 35));
            Text("CONSEJO: " + Tips[Game.GameTime / TipMs % Tips.Length], 643f, 0.42f, Color.FromArgb(255, 245, 225, 160));
            Rect(240f, 676f, 800f, 12f, Color.FromArgb(255, 40, 40, 44));
            Rect(241f, 677f, 798f * progress, 10f, Color.FromArgb(255, 210, 45, 38));
            Text("Preparando la zona" + new string('.', 1 + Game.GameTime / 400 % 3) + $"  {(int)(progress * 100f)} %", 690f, 0.32f, Color.White);
            return true;
        }

        public void Draw(float progress, int zombies)
        {
            Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
            if (DrawPicture(progress)) return;
            Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 7);
            Rect(0f, 0f, 1280f, 720f, Color.FromArgb(255, 8, 8, 9));
            // Franjas rojas que laten y marco superior e inferior.
            int pulse = 90 + (int)(60 * Math.Abs(Math.Sin(Game.GameTime / 600.0)));
            Rect(0f, 92f, 1280f, 3f, Color.FromArgb(pulse, 170, 20, 20));
            Rect(0f, 610f, 1280f, 3f, Color.FromArgb(pulse, 170, 20, 20));
            for (int i = 0; i < 16; i++)
                Rect(i * 90f, 0f, 45f, 14f, Color.FromArgb(160, 190, 140, 20));
            for (int i = 0; i < 16; i++)
                Rect(i * 90f + 45f, 706f, 45f, 14f, Color.FromArgb(160, 190, 140, 20));

            Text("ÚLTIMO REFUGIO", 190f, 1.6f, Color.FromArgb(255, 205, 40, 35), GTA.UI.Font.Pricedown);
            Text("Los Santos ha caído", 285f, 0.55f, Color.Gainsboro);
            Text($"{zombies} infectados merodeando", 420f, 0.4f, Color.Silver);
            Rect(390f, 460f, 500f, 12f, Color.FromArgb(255, 45, 45, 48));
            Rect(390f, 460f, 500f * progress, 12f, Color.FromArgb(255, 180, 30, 30));
            Text("Preparando la zona" + new string('.', 1 + Game.GameTime / 400 % 3), 482f, 0.35f, Color.Gray);
            Text("CONSEJO: " + Tips[Game.GameTime / TipMs % Tips.Length], 640f, 0.4f, Color.FromArgb(255, 215, 190, 120));
        }

        private static void Text(string text, float y, float scale, Color color,
            GTA.UI.Font font = GTA.UI.Font.ChaletLondon)
        {
            Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 7);
            new TextElement(text, new PointF(640f, y), scale, color, font, Alignment.Center).Draw();
        }

        private static void Rect(float x, float y, float width, float height, Color c) =>
            Function.Call(Hash.DRAW_RECT, (x + width / 2f) / 1280f, (y + height / 2f) / 720f,
                width / 1280f, height / 720f, c.R, c.G, c.B, c.A);
    }
}
