using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Weapons;

namespace UltimoRefugio.Bag
{
    /// <summary>Un tipo de munición: los grupos de arma que la usan y lo que da cada unidad de sus objetos.</summary>
    internal sealed class AmmoFamily
    {
        public string LooseId, MagId;
        public int LooseRounds, MagRounds;
        public uint[] Groups;

        /// <summary>El nombre del objeto de munición suelta.</summary>
        public string Name => UltimoRefugio.Items.ItemCatalog.Get(LooseId).Name;
    }

    /// <summary>Qué objetos ammo_* y mag_* recargan qué armas (datos puros). La usa el recargado y la ficha de la mochila.</summary>
    internal static class AmmoTable
    {
        private static readonly AmmoFamily[] Families =
        {
            new AmmoFamily { LooseId = "ammo_pistol", LooseRounds = 4, MagId = "mag_pistol", MagRounds = 12, Groups = new[] { WeaponSlots.PistolGroup } },
            new AmmoFamily { LooseId = "ammo_smg", LooseRounds = 5, MagId = "mag_smg", MagRounds = 30, Groups = new[] { WeaponSlots.SmgGroup } },
            new AmmoFamily { LooseId = "ammo_shotgun", LooseRounds = 2, Groups = new[] { WeaponSlots.ShotgunGroup } },
            new AmmoFamily { LooseId = "ammo_rifle", LooseRounds = 4, MagId = "mag_rifle", MagRounds = 30, Groups = new[] { WeaponSlots.RifleGroup, WeaponSlots.MgGroup } },
            new AmmoFamily { LooseId = "ammo_sniper", LooseRounds = 1, Groups = new[] { WeaponSlots.SniperGroup } },
        };

        /// <summary>La familia del objeto; nulo si no es munición.</summary>
        public static AmmoFamily OfItem(string itemId) => Families.FirstOrDefault(f => f.LooseId == itemId || (itemId != null && f.MagId == itemId));

        /// <summary>La familia que usan las armas de ese grupo; nulo si no hay objeto que las recargue.</summary>
        public static AmmoFamily OfGroup(uint group) => Families.FirstOrDefault(f => f.Groups.Contains(group));

        /// <summary>Balas que da una unidad del objeto; 0 si no es munición.</summary>
        public static int RoundsPerUnit(string itemId)
        {
            var family = OfItem(itemId);
            return family == null ? 0 : family.MagId == itemId ? family.MagRounds : family.LooseRounds;
        }
    }
}
