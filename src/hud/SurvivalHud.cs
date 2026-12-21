using System;
using System.Drawing;
using UltimoRefugio.Resources;
using UltimoRefugio.Survivors;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Huds
{
    /// <summary>
    /// HUD de supervivencia en tarjetas a la derecha (bajo el indicador de guardado): medidores con icono,
    /// fila de existencias y grupo. Solo presentación; los datos vienen de inventario, necesidades y comunidad.
    /// </summary>
    internal sealed class SurvivalHud
    {
        private const float Left = 1040f, Top = 84f, Width = 224f, Pad = 12f, Gap = 8f, MaxMembers = 6;
        private static readonly Color Orange = Color.FromArgb(255, 232, 150, 50);
        private static readonly Color Blue = Color.FromArgb(255, 70, 160, 230);
        private static readonly Color Amber = Color.FromArgb(255, 217, 164, 65);
        private static readonly Color Pink = Color.FromArgb(255, 236, 110, 130);
        private static readonly Color Green = Color.FromArgb(255, 110, 190, 120);

        private readonly Inventory _inventory;
        private readonly Needs _needs;
        private readonly Community _community;
        private readonly DrivingHud _driving = new DrivingHud();

        public SurvivalHud(Inventory inventory, Needs needs, Community community)
        {
            _inventory = inventory;
            _needs = needs;
            _community = community;
        }

        /// <summary>Blindaje del vehículo en que va el jugador, para la tarjeta de conducción.</summary>
        public System.Func<GTA.Vehicle, int> ArmorOf { set { _driving.ArmorOf = value; } }

        public void Draw(float? fuel, float? car, string banner)
        {
            var ped = GTA.Game.Player.Character;
            // Parpadea como las estrellas de búsqueda.
            if (banner != null && GTA.Game.GameTime / 500 % 2 == 0)
                UiKit.Text(banner, Left + Width, Top - 26f, 0.4f, HudWidgets.Warn, GTA.UI.Alignment.Right, bold: true);

            float y = Top;
            y += Meters(ped, y) + Gap;
            y += Chips(y) + Gap;
            Group(y);
            if (ped.CurrentVehicle is GTA.Vehicle driven) _driving.Draw(driven, fuel, car);
        }

        private float Meters(GTA.Ped ped, float y)
        {
            const float rows = 4, rowH = 24f, h = Pad * 2f + rows * rowH - 6f;
            HudWidgets.Card(Left, y, Width, h);
            int floor = UltimoRefugio.Character.Wardrobe.Floor;
            float health = Math.Max(0f, Math.Min(100f, 100f * (ped.Health - floor) / Math.Max(1, ped.MaxHealth - floor)));
            var slots = _inventory.Slots;
            float load = slots.MaxWeight > 0f ? slots.Weight / slots.MaxWeight : 0f;
            float x = Left + Pad, w = Width - 2f * Pad, ry = y + Pad;
            HudWidgets.Meter("ic_heart", x, ry, w, health / 100f, HudWidgets.Lerp(HudWidgets.Warn, Green, health / 100f), ((int)health).ToString());
            HudWidgets.Meter("ic_food", x, ry + rowH, w, _needs.Food / 100f, Orange, ((int)_needs.Food).ToString());
            HudWidgets.Meter("ic_drop", x, ry + rowH * 2, w, _needs.Water / 100f, Blue, ((int)_needs.Water).ToString());
            HudWidgets.Meter("ic_weight", x, ry + rowH * 3, w, load, load > 0.9f ? HudWidgets.Warn : Amber,
                $"{slots.Weight:0}/{slots.MaxWeight:0}", lowIsBad: false);
            return h;
        }

        private float Chips(float y)
        {
            const float rowH = 22f, h = Pad * 2f + rowH * 2f - 6f, cell = (Width - 2f * Pad) / 3f;
            HudWidgets.Card(Left, y, Width, h);
            bool hungry = _needs.Food < 25f, thirsty = _needs.Water < 25f;
            var rest = new (string, string, Color, bool)[]
            {
                ("ic_food", _inventory.Food.ToString(), Orange, hungry && _inventory.Food == 0),
                ("ic_drop", _inventory.Water.ToString(), Blue, thirsty && _inventory.Water == 0),
                ("ic_medicine", _inventory.Medicine.ToString(), Pink, false),
                ("ic_fuel", _inventory.Fuel.ToString(), Amber, false),
                ("ic_coin", _inventory.Wealth.ToString(), Color.FromArgb(255, 235, 200, 90), false),
                ("ic_shield", _community.Morale.ToString(), HudWidgets.Lerp(HudWidgets.Warn, Green, _community.Morale / 100f), _community.Morale < 25),
            };
            for (int i = 0; i < rest.Length; i++)
                HudWidgets.Chip(rest[i].Item1, Left + Pad + cell * (i % 3), y + Pad + rowH * (i / 3), rest[i].Item2, rest[i].Item3, rest[i].Item4);
            return h;
        }

        private void Group(float y)
        {
            int count = _community.Members.Count;
            if (count == 0) return;
            int shown = (int)Math.Min(count, MaxMembers);
            float h = Pad * 2f + shown * 20f - 4f + (count > shown ? 16f : 0f);
            HudWidgets.Card(Left, y, Width, h);
            for (int i = 0; i < shown; i++)
            {
                var m = _community.Members[i];
                float ry = y + Pad + i * 20f;
                HudWidgets.Icon("mi_person", Left + Pad, ry, 16f, SkillColor(m.Skill));
                UiKit.Text(m.Name, Left + Pad + 22f, ry, 0.3f, UiTheme.Text);
                UiKit.Text(m.Skill.ToString(), Left + Width - Pad, ry, 0.26f, UiTheme.Muted, GTA.UI.Alignment.Right);
            }
            if (count > shown) UiKit.Text($"+{count - shown} más", Left + Pad, y + Pad + shown * 20f - 4f, 0.26f, UiTheme.Muted);
        }

        private static Color SkillColor(Skill skill) =>
            skill == Skill.Medico ? Pink : skill == Skill.Soldado ? Blue : Amber;
    }
}
