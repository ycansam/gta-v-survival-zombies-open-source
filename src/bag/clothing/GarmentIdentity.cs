using GTA;
using UltimoRefugio.Character;

namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>Identidad de una prenda (nombre en español y protección) a partir de sus índices reales de hueco/drawable/textura.</summary>
    internal static class GarmentIdentity
    {
        /// <summary>Chaleco antibalas: en los personajes propios todo drawable del hueco 9 (distinto de 0) es armadura corporal (no verificado por nombre).</summary>
        private static readonly GarmentTypes.Type BodyArmor = GarmentTypes.T(ProtectionTable.BodyArmor, GarmentTypes.Form.Masc, ProtectionTable.OfType(ProtectionTable.BodyArmor));

        public static bool IsFemale(int model) => model == Game.GenerateHash("mp_f_freemode_01");

        public static bool CurrentIsFemale => IsFemale(Game.Player.Character.Model.Hash);

        public static GarmentTypes.Type TypeOf(bool female, bool prop, int slot, bool custom, int drawable, int texture, out string realName)
        {
            realName = null;
            if (!custom) return GarmentTypes.Generic(prop, slot, false);
            if (!prop && slot == 9) return drawable > 0 ? BodyArmor : GarmentTypes.Generic(false, 9, true);
            realName = GarmentCatalog.Find(female, prop, slot, drawable < 0 ? 0 : drawable, texture < 0 ? 0 : texture);
            return GarmentRules.Match(prop, slot, realName) ?? GarmentTypes.Generic(prop, slot, true);
        }

        public static int Protection(bool female, bool prop, int slot, bool custom, int drawable, int texture)
        {
            string name;
            return TypeOf(female, prop, slot, custom, drawable, texture, out name).Protection;
        }

        /// <summary>Nombre en español; sin color en uniformes y protecciones altas (salvo pantalones y calzado).</summary>
        public static string Name(bool female, bool prop, int slot, bool custom, int drawable, int texture)
        {
            string real;
            var type = TypeOf(female, prop, slot, custom, drawable, texture, out real);
            if (real == null || (type.Protection >= 10 && slot != 4 && slot != 6)) return type.Name;
            string color = GarmentColors.Of(real, type.Form);
            return color.Length == 0 ? type.Name : type.Name + " " + color;
        }
    }
}
