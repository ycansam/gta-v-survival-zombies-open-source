using System.Collections.Generic;
using System.Linq;
using static UltimoRefugio.Items.LootGroup;
using static UltimoRefugio.Items.Rarity;

namespace UltimoRefugio.Items
{
    /// <summary>Las armas como objetos del botín (datos puros). La munición cargada va en <see cref="ItemStack.Charge"/>.</summary>
    internal static class WeaponCatalog
    {
        private static readonly ItemDef[] All =
        {
            // Cuerpo a cuerpo
            M("wpn_bottle", "bottle", "Botella rota", Common, 0.5f, 1),
            M("wpn_hammer", "hammer", "Martillo", Common, 1f, 3),
            M("wpn_wrench", "wrench", "Llave inglesa", Common, 1.5f, 3),
            M("wpn_crowbar", "crowbar", "Palanca", Common, 2f, 4),
            M("wpn_knife", "knife", "Cuchillo", Common, 0.3f, 4),
            M("wpn_poolcue", "poolcue", "Palo de billar", Common, 0.8f, 2),
            M("wpn_golfclub", "golfclub", "Palo de golf", Common, 1f, 3),
            M("wpn_bat", "bat", "Bate", Uncommon, 1.2f, 6),
            M("wpn_switchblade", "switchblade", "Navaja", Uncommon, 0.2f, 6),
            M("wpn_nightstick", "nightstick", "Porra", Uncommon, 0.8f, 6),
            M("wpn_machete", "machete", "Machete", Uncommon, 1f, 9),
            M("wpn_hatchet", "hatchet", "Hacha de mano", Uncommon, 1.2f, 9),
            M("wpn_knuckle", "knuckle", "Puño americano", Rare, 0.3f, 10),
            M("wpn_dagger", "dagger", "Puñal", VeryRare, 0.5f, 14),
            M("wpn_battleaxe", "battleaxe", "Hacha de batalla", Epic, 3f, 35),
            M("wpn_candycane", "candycane", "Bastón de caramelo", Epic, 0.7f, 20),
            M("wpn_stonehatchet", "stone_hatchet", "Hacha de piedra", Legendary, 1.5f, 60),
            // Pistolas y revólveres
            P("wpn_pistol", "pistol", "Pistola", Uncommon),
            P("wpn_snspistol", "snspistol", "Pistola compacta", Uncommon),
            P("wpn_combatpistol", "combatpistol", "Pistola de servicio", Uncommon),
            P("wpn_doubleaction", "doubleaction", "Revólver de doble acción", Rare),
            P("wpn_revolver", "revolver", "Revólver pesado", Rare),
            P("wpn_vintagepistol", "vintagepistol", "Pistola antigua", Rare),
            P("wpn_heavypistol", "heavypistol", "Pistola pesada", Rare),
            P("wpn_pistol50", "pistol50", "Pistola del .50", VeryRare),
            P("wpn_ceramicpistol", "ceramicpistol", "Pistola de cerámica", VeryRare),
            P("wpn_pistolmk2", "pistol_mk2", "Pistola mejorada", Epic),
            P("wpn_appistol", "appistol", "Pistola automática", Epic),
            P("wpn_navyrevolver", "navyrevolver", "Revólver de marina", Epic),
            // Armas largas
            G("wpn_sawnoff", "sawnoffshotgun", "Escopeta recortada", Rare),
            G("wpn_dbshotgun", "dbshotgun", "Escopeta de dos cañones", Rare),
            G("wpn_pumpshotgun", "pumpshotgun", "Escopeta de corredera", Rare),
            G("wpn_microsmg", "microsmg", "Microsubfusil", VeryRare),
            G("wpn_minismg", "minismg", "Subfusil pequeño", VeryRare),
            G("wpn_smg", "smg", "Subfusil", VeryRare),
            G("wpn_combatpdw", "combatpdw", "Subfusil táctico", Epic),
            G("wpn_assaultsmg", "assaultsmg", "Subfusil de asalto", Epic),
            G("wpn_combatshotgun", "combatshotgun", "Escopeta de combate", Epic),
            G("wpn_heavyshotgun", "heavyshotgun", "Escopeta pesada", Epic),
            G("wpn_carbine", "carbinerifle", "Carabina", Epic),
            G("wpn_assaultrifle", "assaultrifle", "Fusil de asalto", Epic),
            G("wpn_compactrifle", "compactrifle", "Fusil compacto", Epic),
            G("wpn_specialcarbine", "specialcarbine", "Carabina especial", Epic),
            G("wpn_bullpup", "bullpuprifle", "Fusil bullpup", Epic),
            G("wpn_advancedrifle", "advancedrifle", "Fusil avanzado", Legendary),
            G("wpn_militaryrifle", "militaryrifle", "Fusil militar", Legendary),
            G("wpn_heavyrifle", "heavyrifle", "Fusil pesado", Legendary),
            G("wpn_tacticalrifle", "tacticalrifle", "Carabina de servicio", Legendary),
            G("wpn_carbinemk2", "carbinerifle_mk2", "Carabina mejorada", Legendary),
            G("wpn_mg", "mg", "Ametralladora", Legendary),
            G("wpn_combatmg", "combatmg", "Ametralladora de combate", Legendary),
            G("wpn_sniper", "sniperrifle", "Fusil de precisión", Legendary),
            G("wpn_marksman", "marksmanrifle", "Fusil de tirador", Legendary),
            G("wpn_heavysniper", "heavysniper", "Fusil de precisión pesado", Legendary),
        };

        private static readonly Dictionary<uint, ItemDef> Hashes = All.ToDictionary(d => d.Weapon);

        public static IReadOnlyList<ItemDef> Items => All;

        /// <summary>Nulo si el arma no está en el catálogo.</summary>
        public static ItemDef ByHash(uint hash) => Hashes.TryGetValue(hash, out var def) ? def : null;

        /// <summary>El hash de nombres del juego (Jenkins «one at a time» en minúsculas).</summary>
        public static uint Joaat(string name)
        {
            uint h = 0;
            unchecked
            {
                foreach (char c in name.ToLowerInvariant())
                {
                    h += c;
                    h += h << 10;
                    h ^= h >> 6;
                }
                h += h << 3;
                h ^= h >> 11;
                h += h << 15;
            }
            return h;
        }

        private static ItemDef M(string id, string model, string name, Rarity rarity, float kg, int value) =>
            Weapon(id, model, name, Melee, rarity, kg, value);

        private static ItemDef P(string id, string model, string name, Rarity rarity) =>
            Weapon(id, model, name, CommonGun, rarity, 1f, rarity == Uncommon ? 20 : rarity == Rare ? 35 : rarity == VeryRare ? 50 : 70);

        private static ItemDef G(string id, string model, string name, Rarity rarity) =>
            Weapon(id, model, name, RareGun, rarity, 3.5f, rarity == Rare ? 45 : rarity == VeryRare ? 60 : rarity == Epic ? 80 : 150);

        private static ItemDef Weapon(string id, string model, string name, LootGroup group, Rarity rarity, float kg, int value) =>
            new ItemDef(id, name, ItemCategory.Weapon, rarity, kg, 1, value, true, group, Joaat("weapon_" + model));
    }
}
