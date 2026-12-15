using System.Drawing;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Resources;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Huds
{
    /// <summary>Existencias, grupo y barras de hambre, sed y gasolina.</summary>
    internal sealed class SurvivalHud
    {
        private readonly Inventory _inventory;
        private readonly Needs _needs;
        private readonly Community _community;

        public SurvivalHud(Inventory inventory, Needs needs, Community community)
        {
            _inventory = inventory;
            _needs = needs;
            _community = community;
        }

        // Pegado a la derecha y a media altura: arriba a la izquierda salen las ayudas del juego.
        private const float Right = 1260f, Top = 180f, Width = 130f;

        public void Draw(float? fuel, float? car, string banner)
        {
            // Parpadea como las estrellas de búsqueda.
            if (banner != null && GTA.Game.GameTime / 500 % 2 == 0) Text(banner, Top - 30f, 0.45f);
            Text($"Comida {_inventory.Food}   Agua {_inventory.Water}   Medicinas {_inventory.Medicine}", Top, 0.3f);
            Text($"Materiales {_inventory.Materials}   Garrafas {_inventory.Fuel}   Moral {_community.Morale}", Top + 20f, 0.3f);
            float y = Top + 44f;
            Text("H o cruceta arriba: ayuda", Top + 40f + 122f + _community.Members.Count * 18f, 0.26f);
            var ped = GTA.Game.Player.Character;
            int floor = UltimoRefugio.Character.Wardrobe.Floor;
            float health = 100f * (ped.Health - floor) / System.Math.Max(1, ped.MaxHealth - floor);
            Bar("SALUD", System.Math.Max(0f, System.Math.Min(100f, health)), y + 66f, Color.FromArgb(230, 80, 180, 80));
            Bar("COMIDA", _needs.Food, y, Color.FromArgb(230, 214, 140, 45));
            Bar("AGUA", _needs.Water, y + 22f, Color.FromArgb(230, 60, 150, 220));
            if (fuel.HasValue) Bar("GASOLINA", fuel.Value, y + 44f, Color.FromArgb(230, 190, 60, 60));
            if (car.HasValue) Bar("COCHE", car.Value, y + 88f, Color.FromArgb(230, 170, 170, 175));
            float line = y + 106f;
            foreach (var member in _community.Members) Text($"{member.Name} ({member.Skill})", line += 18f, 0.28f);
        }

        private static void Text(string text, float y, float scale, float x = Right) =>
            new TextElement(text, new PointF(x, y), scale, Color.White, GTA.UI.Font.ChaletLondon,
                Alignment.Right, false, true).Draw();

        // Coordenadas de texto sobre 1280x720; DRAW_RECT usa fracciones de pantalla.
        private static void Bar(string label, float percent, float y, Color color)
        {
            const float left = Right - Width, height = 9f;
            Text(label, y, 0.28f, left - 8f);
            Rect(left, y + 5f, Width, height, Color.FromArgb(150, 0, 0, 0));
            Rect(left, y + 5f, Width * percent / 100f, height, percent < 20f ? Color.Red : color);
        }

        private static void Rect(float x, float y, float width, float height, Color c) =>
            Function.Call(Hash.DRAW_RECT, (x + width / 2f) / 1280f, (y + height / 2f) / 720f,
                width / 1280f, height / 720f, c.R, c.G, c.B, c.A);
    }
}
