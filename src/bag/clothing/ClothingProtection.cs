using System.Collections.Generic;
using GTA;
using GTA.Native;
using UltimoRefugio.Character;

namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>Protección (% de daño evitado) de cada prenda puesta y su total con tope.</summary>
    internal static class ClothingProtection
    {
        /// <summary>Protección de una prenda concreta.</summary>
        public static int Of(Garment g) => GarmentWear.Protect(!Wardrobe.IsCustom ? g.Bonus
            : GarmentIdentity.Protection(GarmentIdentity.IsFemale(g.Model), g.Prop, g.Slot, Wardrobe.IsCustom, g.Drawable, g.Texture),
            GarmentWear.Key(g.Model, g.Prop, g.Slot, g.Drawable, g.Texture));

        /// <summary>Protección de lo que lleva puesto en un hueco; 0 si va sin nada.</summary>
        public static int Worn(Ped ped, bool prop, int slot)
        {
            int drawable = Function.Call<int>(prop ? Hash.GET_PED_PROP_INDEX : Hash.GET_PED_DRAWABLE_VARIATION, ped, slot);
            if (drawable < 0 || (!prop && NakedLook.Is(ped, false, slot, drawable))) return 0;
            int texture = Function.Call<int>(prop ? Hash.GET_PED_PROP_TEXTURE_INDEX : Hash.GET_PED_TEXTURE_VARIATION, ped, slot);
            int raw = !Wardrobe.IsCustom ? StoryArmor.Of(ped.Model.Hash, prop, slot, drawable, texture)
                : GarmentIdentity.Protection(NakedLook.IsFemale(ped), prop, slot, Wardrobe.IsCustom, drawable, texture);
            return GarmentWear.Protect(raw, GarmentWear.Key(ped.Model.Hash, prop, slot, drawable, texture));
        }

        /// <summary>Total del personaje (0-<see cref="GarmentTypes.Cap"/>).</summary>
        public static int Total(Ped ped)
        {
            bool custom = Wardrobe.IsCustom;
            int sum = Worn(ped, true, 0) + Worn(ped, true, 1) + Worn(ped, false, 1) + Worn(ped, false, custom ? 11 : 3)
                + Worn(ped, false, 9) + Worn(ped, false, 4) + Worn(ped, false, 6);
            return Cap(sum);
        }

        /// <summary>Total a partir de los huecos ya leídos del maniquí.</summary>
        public static int Total(IEnumerable<EquipSlot> slots)
        {
            int sum = 0;
            foreach (var slot in slots) sum += slot.Protection;
            return Cap(sum);
        }

        private static int Cap(int sum) => sum > GarmentTypes.Cap ? GarmentTypes.Cap : sum;
    }
}
