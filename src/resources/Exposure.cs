using GTA;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Character;
using UltimoRefugio.Config;
using UltimoRefugio.Bag;

namespace UltimoRefugio.Resources
{
    /// <summary>Lluvia y nieve a la intemperie sin ropa suficiente: se gasta más energía y la nieve hace daño.</summary>
    internal sealed class Exposure
    {
        private readonly Needs _needs;
        private int _next, _wet;

        public Exposure(Needs needs) => _needs = needs;

        public void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + ClothingSettings.ExposureMs;
            var weather = World.Weather;
            bool snow = weather == Weather.Snowing || weather == Weather.Blizzard || weather == Weather.Snowlight;
            bool rain = weather == Weather.Raining || weather == Weather.ThunderStorm;
            bool exposed = (snow || rain) && !player.IsInVehicle() && Scenario.Indoors.At(player.Position) == 0;
            int before = _wet;
            _wet = Wetness.Next(_wet, exposed);
            if (_wet >= Wetness.Soaked) Function.Call(Hash.SET_PED_WETNESS_HEIGHT, player, 2f);
            else if (before >= Wetness.Soaked) Function.Call(Hash.CLEAR_PED_WETNESS, player);
            // La lluvia lava la sangre; llevarla encima revuelve el estómago.
            if (rain && exposed && _wet >= Wetness.Soaked && Bag.Clothing.GarmentStains.Wash()) UltimoRefugio.Ui.Notices.Info("La lluvia limpia tu ropa.");
            else if (Bag.Clothing.GarmentStains.AnyBloody) _needs.Food = System.Math.Max(0f, _needs.Food - ClothingSettings.ExposureFood / 2f);
            if (!exposed) return;
            if (Wetness.Warmth(Covered(player), _wet) >= (snow ? ClothingSettings.SnowNeeds : ClothingSettings.RainNeeds)) return;
            _needs.Food = System.Math.Max(0f, _needs.Food - ClothingSettings.ExposureFood);
            if (snow) player.ApplyDamage(ClothingSettings.SnowDamage);
            UltimoRefugio.Ui.Notices.Warn(snow ? "Te congelas: abrígate o busca techo." : "Estás empapado: abrígate o busca techo.");
        }

        // Partes del cuerpo vestidas: torso, piernas, pies, cabeza y manos o máscara.
        private static int Covered(Ped player)
        {
            int count = 0;
            foreach (int slot in new[] { Wardrobe.IsCustom ? 11 : 3, 4, 6 })
                if (!NakedLook.Is(player, false, slot, Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, player, slot))) count++;
            if (Function.Call<int>(Hash.GET_PED_PROP_INDEX, player, 0) >= 0) count++;
            if (Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, player, 1) > 0) count++;
            return count;
        }
    }
}
