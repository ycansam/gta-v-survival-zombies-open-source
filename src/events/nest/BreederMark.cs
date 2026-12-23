using System.Drawing;
using GTA;
using GTA.Math;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Events
{
    /// <summary>Lo que distingue a un criador: su punto en el mapa, un resplandor enfermizo y su nombre con la vida al acercarse.</summary>
    internal sealed class BreederMark
    {
        private static readonly Color Glow = Color.FromArgb(255, 150, 220, 40);
        private static readonly Color Accent = Color.FromArgb(255, 186, 104, 214);
        private Blip _blip;

        public void Draw(Ped breeder, Ped player)
        {
            if (_blip == null || !_blip.Exists()) _blip = Pin(breeder);
            var at = breeder.Position;
            float distance = at.DistanceTo(player.Position);
            if (distance > BreederSettings.GlowRange) return;
            World.DrawLightWithRange(at + new Vector3(0f, 0f, 0.2f), Glow, 2.5f, 2f);
            if (distance > BreederSettings.NameRange || !UiKit.Project(at + new Vector3(0f, 0f, 1.25f), out float x, out float y)) return;
            float life = System.Math.Max(0, breeder.Health - 100) + breeder.Armor;
            UiKit.Text("CRIADOR", x, y - 28f, 0.34f, Accent, Alignment.Center, true);
            UiKit.Bar(x - 40f, y - 7f, 80f, 5f, life / (BreederSettings.Health - 100 + BreederSettings.Armor), Accent);
        }

        public void Remove()
        {
            if (_blip != null && _blip.Exists()) _blip.Delete();
            _blip = null;
        }

        private static Blip Pin(Ped breeder)
        {
            var blip = breeder.AddBlip();
            blip.Sprite = BlipSprite.Standard;
            blip.Color = BlipColor.Purple;
            blip.Scale = BreederSettings.BlipScale;
            blip.Name = "Criador";
            blip.IsShortRange = true;
            return blip;
        }
    }
}
