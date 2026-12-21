using GTA;
using UltimoRefugio.Character;

namespace UltimoRefugio.Bag
{
    /// <summary>
    /// La variante «sin prenda» de cada hueco de ropa. En los personajes propios (freemode) son valores conocidos
    /// pero ESTIMADOS (camiseta 11 → 15, pantalones 4 → 21 hombre / 15 mujer, calzado 6 → 34 hombre / 35 mujer);
    /// en los de la historia y en el resto de huecos es el drawable 0 del hueco.
    /// </summary>
    internal static class NakedLook
    {
        public static bool IsFemale(Ped ped) => ped.Model.Hash == Game.GenerateHash("mp_f_freemode_01");

        /// <summary>Drawable que deja el hueco sin prenda; -1 para accesorios de ped (se limpian).</summary>
        public static int Drawable(Ped ped, bool prop, int slot)
        {
            if (prop) return -1;
            if (!Wardrobe.IsCustom) return 0;
            bool female = IsFemale(ped);
            switch (slot)
            {
                case 11: return 15;
                case 4: return female ? 15 : 21;
                case 6: return female ? 35 : 34;
                default: return 0;
            }
        }

        public static bool Is(Ped ped, bool prop, int slot, int drawable) =>
            prop ? drawable < 0 : drawable <= 0 || drawable == Drawable(ped, false, slot);

        public static Garment Bare(Ped ped, bool prop, int slot) => new Garment
        {
            Model = ped.Model.Hash, Prop = prop, Slot = slot, Drawable = Drawable(ped, prop, slot), Texture = 0,
        };
    }
}
