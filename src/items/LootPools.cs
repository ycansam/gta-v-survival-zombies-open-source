using System;
using System.Collections.Generic;
using System.Linq;
using static UltimoRefugio.Items.LootGroup;
using static UltimoRefugio.Items.LootPlace;

namespace UltimoRefugio.Items
{
    /// <summary>Único sitio que decide qué objetos concretos de cada grupo salen en cada lugar.</summary>
    internal static class LootPools
    {
        private static readonly Dictionary<(LootPlace, LootGroup), ItemDef[]> Cache = new Dictionary<(LootPlace, LootGroup), ItemDef[]>();

        public static IReadOnlyList<ItemDef> For(LootPlace place, LootGroup group)
        {
            if (!Cache.TryGetValue((place, group), out var pool)) Cache[(place, group)] = pool = Build(place, group);
            return pool;
        }

        private static ItemDef[] Build(LootPlace place, LootGroup group)
        {
            string ids = Ids(place, group);
            if (ids == null) return ItemCatalog.Items.Where(d => d.Group == group && !d.Restricted).ToArray();
            return ids.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(id => Find(id, group)).ToArray();
        }

        private static ItemDef Find(string id, LootGroup group)
        {
            bool weapon = group == Melee || group == CommonGun || group == RareGun;
            var def = ItemCatalog.Get(weapon ? "wpn_" + id : id);
            if (def == null || def.Group != group) throw new InvalidOperationException($"Pool de botín erróneo: {id} en {group}");
            return def;
        }

        private static bool Military(LootPlace p) => p == LootPlace.Military || p == Bunker || p == Soldier || p == CarMilitary
            || p == MilBarracks || p == MilArmory || p == MilDepot || p == MilOffice;

        private static bool Police(LootPlace p) => p == LootPlace.Police || p == CarPolice || p == Government;

        private static string Ids(LootPlace place, LootGroup group)
        {
            switch (group)
            {
                case Melee: return MeleeIds(place);
                case CommonGun: return PistolIds(place);
                case RareGun: return LongGunIds(place);
                case Clothing: return ClothingIds(place);
                case Ammo:
                    return Military(place) || place == Armory ? "ammo_pistol ammo_smg ammo_shotgun ammo_rifle ammo_sniper mag_pistol mag_smg mag_rifle" : null;
                case Food: return Military(place) ? "food_meal food_can" : null;
                case LootGroup.Backpack: return Military(place) ? "bag_medium bag_large" : null;
                case Medicine:
                    if (place == Strongbox) return "antibiotics medkit painkillers";
                    if (place == Bathroom) return "bandage painkillers antiseptic";
                    return Military(place) || place == Hospital || place == Pharmacy || place == CarAmbulance || place == FireStation
                        ? "bandage painkillers medkit antibiotics antiseptic saline surgical_kit" : null;
                case Gear: return Police(place) || place == Armory || place == Locker ? "flashlight handcuffs gun_case" : null;
                case Electronic: return place == LootPlace.Police || place == CarPolice ? "radio batteries" : null;
                case Special:
                    // Lo de valor y los recuerdos son de la gente; en lo militar solo hay credenciales y papeles.
                    if (Military(place)) return "keycard mil_case note_soldier note_radio map_stash key_site";
                    if (place == Strongbox) return "jewels watch figurine car_key key_site map_stash briefcase";
                    return (place == Government ? "keycard mil_case " : "")
                        + "jewels watch figurine photo briefcase car_key safe_key key_site map_stash note_clinic note_family note_guard note_radio note_driver";
                default: return null;
            }
        }

        private static string MeleeIds(LootPlace place)
        {
            if (Police(place) || place == Armory || place == Locker) return "nightstick knife switchblade bat knuckle";
            if (Military(place)) return "knife machete hatchet dagger battleaxe stonehatchet";
            switch (place)
            {
                case Home: return "knife bottle hammer wrench crowbar golfclub bat switchblade hatchet candycane";
                case Restaurant: return "knife bottle machete";
                case Kitchen: return "knife bottle";
                case Bathroom: return "bottle";
                case Bedroom: return "knife bat switchblade golfclub";
                case Factory: case CarVan: return "wrench hammer crowbar bat hatchet";
                case Supermarket: return "knife bottle hammer bat";
                case Bar: return "bottle poolcue knife bat switchblade knuckle";
                case Workshop: case Garage: case Station: case Truck: case CarIndustrial: case CarTrunk: case Warehouse:
                    return "wrench hammer crowbar bat hatchet machete";
                case Construction: return "hammer crowbar wrench hatchet";
                case Camp: return "knife bottle hammer hatchet machete dagger stonehatchet";
                case FireStation: return "hatchet crowbar hammer battleaxe";
                case Office: case Hospital: case Pharmacy: case ClothingStore: case Textile: case CarAmbulance:
                    return "bottle knife hammer golfclub switchblade";
                default: return "bottle knife hammer crowbar bat switchblade golfclub machete knuckle dagger battleaxe";
            }
        }

        private static string PistolIds(LootPlace place)
        {
            if (Police(place) || place == Armory)
                return "pistol snspistol combatpistol doubleaction revolver vintagepistol heavypistol pistol50 ceramicpistol pistolmk2 appistol navyrevolver";
            if (Military(place)) return "pistol combatpistol heavypistol pistolmk2 appistol";
            return "pistol snspistol doubleaction revolver vintagepistol";
        }

        private static string LongGunIds(LootPlace place)
        {
            if (Police(place)) return "pumpshotgun smg combatpdw carbine";
            const string common = "pumpshotgun smg combatpdw assaultsmg combatshotgun heavyshotgun carbine assaultrifle compactrifle specialcarbine bullpup";
            if (place == Armory) return "sawnoff dbshotgun microsmg minismg " + common;
            if (Military(place))
                return common + " advancedrifle militaryrifle heavyrifle tacticalrifle carbinemk2 mg combatmg sniper marksman heavysniper";
            // En casas y campamentos, escopeta de caza.
            if (place == Camp || place == Home) return "dbshotgun sawnoff pumpshotgun";
            return "sawnoff dbshotgun microsmg minismg";
        }

        private static string ClothingIds(LootPlace place)
        {
            if (Police(place)) return "cloth_police cloth_armor cloth_tactical cloth_boots";
            if (Military(place)) return "cloth_military cloth_tactical cloth_vest cloth_armor cloth_boots";
            switch (place)
            {
                case Armory: return "cloth_armor cloth_tactical cloth_vest";
                case ClothingStore: return Unrestricted() + " cloth_work cloth_tactical cloth_police cloth_military cloth_vest";
                case Locker: case Textile: return Unrestricted() + " cloth_work cloth_police cloth_tactical";
                case Workshop: case Construction: case FireStation: return "cloth_work cloth_boots cloth_helmet";
                case Hospital: case CarAmbulance: return "cloth_shirt cloth_pants cloth_shoes cloth_mask";
                default: return null;
            }
        }

        private static string Unrestricted() =>
            string.Join(" ", ItemCatalog.Items.Where(d => d.Group == Clothing && !d.Restricted).Select(d => d.Id));
    }
}
