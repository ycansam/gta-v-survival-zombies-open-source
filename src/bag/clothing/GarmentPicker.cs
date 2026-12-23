using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Character;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>Elige la prenda concreta que corresponde a un objeto de ropa para el cuerpo actual.</summary>
    internal static class GarmentPicker
    {
        private const int CustomTries = 12, RandomTries = 20, ArmorSlot = 9;

        /// <summary>Hueco del personaje propio y nombres de <see cref="GarmentRules"/> que valen en él.</summary>
        private struct Part
        {
            public bool Prop; public int Slot; public string[] Names;
        }

        private static Part C(int slot, params string[] names) => new Part { Slot = slot, Names = names };
        private static Part P(int slot, params string[] names) => new Part { Prop = true, Slot = slot, Names = names };

        private static readonly Dictionary<string, Part[]> Table = new Dictionary<string, Part[]>
        {
            ["cloth_shirt"] = new[] { C(11, "Camiseta", "Camisa") },
            ["cloth_hoodie"] = new[] { C(11, "Sudadera") },
            ["cloth_jacket"] = new[] { C(11, "Chaqueta", "Chaqueta de cuero", "Chaqueta vaquera", "Parka") },
            ["cloth_vest"] = new[] { C(11, "Chaleco táctico") },
            ["cloth_pants"] = new[] { C(4, "Pantalón de vestir", "Pantalón cargo", "Pantalón de chándal") },
            ["cloth_jeans"] = new[] { C(4, "Vaqueros") },
            ["cloth_shorts"] = new[] { C(4, "Pantalón corto") },
            ["cloth_shoes"] = new[] { C(6, "Zapatillas", "Zapatos") },
            ["cloth_boots"] = new[] { C(6, "Botas", "Botas de trabajo", "Botas vaqueras") },
            ["cloth_cap"] = new[] { P(0, "Gorra", "Gorro de lana", "Sombrero") },
            ["cloth_helmet"] = new[] { P(0, "Casco de moto", "Casco de obra") },
            ["cloth_glasses"] = new[] { P(1, "Gafas de sol", "Gafas de aviador", "Gafas de protección") },
            ["cloth_mask"] = new[] { C(1, "Pasamontañas", "Pañuelo facial", "Máscara de gas") },
            ["cloth_work"] = new[] { C(4, "Mono"), P(0, "Casco de obra"), C(6, "Botas de trabajo") },
            ["cloth_tactical"] = new[] { C(11, "Camisa táctica"), C(6, "Botas tácticas"), P(1, "Gafas tácticas") },
            ["cloth_police"] = new[] { P(0, "Casco policial", "Casco antidisturbios"), C(6, "Botas tácticas") },
            ["cloth_military"] = new[] { P(0, "Casco militar", "Gorra militar"), C(4, "Pantalón militar"), C(11, "Camisa táctica", "Camisa blindada") },
            // El chaleco antibalas no tiene nombres: vale cualquier pieza del hueco.
            ["cloth_armor"] = new[] { C(ArmorSlot) },
        };

        private static readonly Dictionary<(bool, string), List<Garment>> Cache = new Dictionary<(bool, string), List<Garment>>();

        /// <summary>Nulo si no hay nada para este cuerpo.</summary>
        public static Garment Pick(string id, Ped ped)
        {
            Table.TryGetValue(id, out var parts);
            if (Wardrobe.IsCustom && parts != null)
            {
                var found = id == "cloth_armor" ? Armor(ped) : FromCatalog(id, parts, ped);
                if (found != null) return found;
            }
            var garment = AtRandom(parts, ped);
            if (garment != null && !Wardrobe.IsCustom)
            {
                garment.Bonus = ProtectionTable.OfItem(id);
                StoryArmor.Remember(garment);
            }
            return garment;
        }

        private static Garment Armor(Ped ped)
        {
            int drawables = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, ped, ArmorSlot);
            if (drawables < 2) return null;
            int drawable = Spawn.Next(1, drawables);
            int textures = Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped, ArmorSlot, drawable);
            return new Garment { Model = ped.Model.Hash, Slot = ArmorSlot, Drawable = drawable, Texture = textures > 1 ? Spawn.Next(0, textures) : 0 };
        }

        private static Garment FromCatalog(string id, Part[] parts, Ped ped)
        {
            bool female = GarmentIdentity.IsFemale(ped.Model.Hash);
            if (!Cache.TryGetValue((female, id), out var rows))
                Cache[(female, id)] = rows = parts.SelectMany(part => GarmentCatalog.Enumerate(female, part.Prop, part.Slot)
                    .Where(r => GarmentRules.Match(part.Prop, part.Slot, r.Name) is GarmentTypes.Type type && part.Names.Contains(type.Name))
                    .Select(r => new Garment { Prop = part.Prop, Slot = part.Slot, Drawable = r.Drawable, Texture = r.Texture })).ToList();
            for (int i = 0; i < CustomTries && rows.Count > 0; i++)
            {
                var row = rows[Spawn.Next(0, rows.Count)];
                if (!Exists(ped, row)) continue;
                return new Garment { Model = ped.Model.Hash, Prop = row.Prop, Slot = row.Slot, Drawable = row.Drawable, Texture = row.Texture };
            }
            return null;
        }

        private static bool Exists(Ped ped, Garment g) =>
            g.Drawable < Function.Call<int>(g.Prop ? Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS
                : Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, ped, g.Slot)
            && g.Texture < Function.Call<int>(g.Prop ? Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS
                : Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped, g.Slot, g.Drawable);

        private static Garment AtRandom(Part[] parts, Ped ped)
        {
            // Huecos equivalentes en este cuerpo; si no hay ninguno, vale cualquier prenda.
            var wanted = (parts ?? new Part[0])
                .Select(p => (p.Prop, Slot: Wardrobe.IsCustom ? p.Slot : Garment.StorySlot(p.Prop, p.Slot == ArmorSlot ? 11 : p.Slot)))
                .Where(s => s.Slot >= 0 && Garment.IsKind(s.Prop, s.Slot)).ToList();
            for (int i = 0; i < RandomTries; i++)
            {
                var garment = Garment.Random(ped);
                if (garment != null && (wanted.Count == 0 || wanted.Contains((garment.Prop, garment.Slot)))) return garment;
            }
            return null;
        }
    }
}
