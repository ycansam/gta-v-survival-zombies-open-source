using static UltimoRefugio.Items.LootGroup;
using static UltimoRefugio.Items.LootPlace;

namespace UltimoRefugio.Items
{
    /// <summary>
    /// Las cajas de saqueo (datos puros). Las armadas traen un arma, solo una, y munición segura; las demás no dan
    /// armas de fuego y casi nunca un arma cuerpo a cuerpo.
    /// </summary>
    internal static class CrateRules
    {
        public static bool Armed(LootPlace place) => place == Armory || place == Police || place == Military;

        public static float Factor(LootPlace place, LootGroup group)
        {
            bool weapon = group == Melee || group == CommonGun || group == RareGun;
            if (Armed(place)) return weapon ? 0f : group == Ammo ? 3f : 1f;
            if (group == CommonGun || group == RareGun) return 0f;
            return group != Melee ? 1f : place == Workshop ? 0.4f : 0.15f;
        }

        /// <summary>Reparto del arma de una caja armada, en tanto por ciento; el resto es arma larga.</summary>
        public static (int Melee, int Pistol) WeaponShares(LootPlace place) =>
            place == Armory ? (40, 50) : place == Police ? (35, 50) : (20, 40);
    }
}
