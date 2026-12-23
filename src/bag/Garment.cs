using GTA;
using GTA.Native;
using UltimoRefugio.Character;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Bag
{
    /// <summary>Una prenda o accesorio para un cuerpo concreto.</summary>
    internal sealed class Garment
    {
        public int Model, Slot, Drawable, Texture;
        /// <summary>Protección propia (%) de una prenda de personaje de la historia.</summary>
        public int Bonus;
        public bool Prop;

        // Nombre, si es accesorio y pieza en el personaje propio y en los de la historia (-1: no tiene).
        private static readonly (string Name, bool Prop, int Custom, int Story)[] Kinds =
        {
            ("Camiseta", false, 11, 3), ("Pantalones", false, 4, 4), ("Calzado", false, 6, 6),
            ("Gorro", true, 0, 0), ("Gafas", true, 1, 1),
        };

        /// <summary>Hueco de los personajes de la historia que equivale al del propio; -1 si no tiene.</summary>
        public static int StorySlot(bool prop, int custom)
        {
            foreach (var kind in Kinds)
                if (kind.Prop == prop && kind.Custom == custom) return kind.Story;
            return -1;
        }

        /// <summary>Si <see cref="Random"/> puede dar prendas de ese hueco en el cuerpo actual.</summary>
        public static bool IsKind(bool prop, int slot)
        {
            foreach (var kind in Kinds)
                if (kind.Prop == prop && (Wardrobe.IsCustom ? kind.Custom : kind.Story) == slot) return true;
            return false;
        }

        public string Label
        {
            get => Clothing.GarmentNames.Of(this);
        }

        public bool Fits(Ped ped) => ped.Model.Hash == Model;

        /// <summary>Una prenda al azar de las que admite el cuerpo actual; nula si no sale nada.</summary>
        public static Garment Random(Ped ped)
        {
            var kind = Kinds[Spawn.Next(0, Kinds.Length)];
            int slot = Wardrobe.IsCustom ? kind.Custom : kind.Story;
            if (slot < 0) return null;
            int drawables = Function.Call<int>(kind.Prop ? Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS
                : Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, ped, slot);
            if (drawables < 2) return null;
            int drawable = Spawn.Next(0, drawables);
            int textures = Function.Call<int>(kind.Prop ? Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS
                : Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped, slot, drawable);
            return new Garment
            {
                Model = ped.Model.Hash, Prop = kind.Prop, Slot = slot, Drawable = drawable,
                Texture = textures > 1 ? Spawn.Next(0, textures) : 0,
            };
        }

        /// <summary>Lo que lleva puesto en el mismo sitio que esta prenda; nulo si va sin nada.</summary>
        public Garment Current(Ped ped)
        {
            int drawable = Function.Call<int>(Prop ? Hash.GET_PED_PROP_INDEX : Hash.GET_PED_DRAWABLE_VARIATION, ped, Slot);
            if (drawable < 0 || (!Prop && NakedLook.Is(ped, false, Slot, drawable))) return null;
            int texture = Function.Call<int>(Prop ? Hash.GET_PED_PROP_TEXTURE_INDEX : Hash.GET_PED_TEXTURE_VARIATION, ped, Slot);
            return new Garment
            {
                Model = ped.Model.Hash, Prop = Prop, Slot = Slot, Drawable = drawable, Texture = texture,
                Bonus = Clothing.StoryArmor.Of(ped.Model.Hash, Prop, Slot, drawable, texture),
            };
        }

        public void Wear(Ped ped)
        {
            if (Prop)
            {
                if (Drawable < 0) { Function.Call(Hash.CLEAR_PED_PROP, ped, Slot); return; }
                Function.Call(Hash.SET_PED_PROP_INDEX, ped, Slot, Drawable, Texture, true);
                return;
            }
            Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, Slot, Drawable, Texture, 0);
            // En el personaje propio la parte de arriba arrastra brazos y camiseta interior.
            if (Wardrobe.IsCustom && Slot == 11)
            {
                Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, 3, 0, 0, 0);
                Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, 8,
                    ped.Model.Hash == Game.GenerateHash("mp_f_freemode_01") ? 14 : 15, 0, 0);
            }
        }

        public string Serialize() => $"{Model}:{(Prop ? 1 : 0)}:{Slot}:{Drawable}:{Texture}" + (Bonus > 0 ? $":{Bonus}" : "");

        public static Garment Parse(string text)
        {
            var p = text.Split(':');
            var item = new Garment();
            if (p.Length < 5 || p.Length > 6 || !int.TryParse(p[0], out item.Model) || !int.TryParse(p[2], out item.Slot)
                || !int.TryParse(p[3], out item.Drawable) || !int.TryParse(p[4], out item.Texture)) return null;
            item.Prop = p[1] == "1";
            if (p.Length == 6) int.TryParse(p[5], out item.Bonus);
            Clothing.StoryArmor.Remember(item);
            return item;
        }
    }
}
