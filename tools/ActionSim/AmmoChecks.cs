using System;
using System.Linq;
using UltimoRefugio.Bag;
using UltimoRefugio.Weapons;

namespace ActionSim
{
    /// <summary>Qué munición vale para qué arma y las cifras de la ficha.</summary>
    internal static class AmmoChecks
    {
        public static void Run(Action<bool, string> check)
        {
            var pistol = new AmmoGun { Kind = BagKind.Weapon, Key = 1, Group = WeaponSlots.PistolGroup, Rounds = 36, Name = "Pistola" };
            var spare = new AmmoGun { Kind = BagKind.Stack, Key = 9, Group = WeaponSlots.PistolGroup, Rounds = 5, Name = "Revólver" };
            var book = new AmmoBook(new[] { spare, pistol }, new[]
            {
                new AmmoStock { Slot = 0, ItemId = "ammo_pistol", Count = 10 },
                new AmmoStock { Slot = 1, ItemId = "mag_pistol", Count = 2 },
                new AmmoStock { Slot = 2, ItemId = "ammo_shotgun", Count = 3 },
            });
            var gun = new BagItem { Kind = BagKind.Weapon, Key = 1 };
            var ammo = new BagItem { Kind = BagKind.Stack, Key = 0 };
            check(book.Reserve(AmmoTable.OfGroup(WeaponSlots.PistolGroup)) == 64, "reserva de pistola: sueltas y cargadores");
            check(book.Matches(gun, ammo) && book.Matches(ammo, gun), "la munición de pistola sirve para la pistola");
            check(!book.Matches(gun, new BagItem { Kind = BagKind.Stack, Key = 2 }), "los cartuchos no sirven para la pistola");
            check(AmmoCard.Summary(book, gun) == "36 balas en el arma, 64 de reserva", "resumen del arma");
            check(AmmoCard.For(book, gun, 36).Any(l => l.Text.Contains("Revólver")), "avisa de la reserva compartida");
            check(AmmoCard.For(book, ammo, 36).Any(l => l.Text.Contains("Pistola (puesta)")), "el montón dice para qué arma sirve");
            check(AmmoTable.OfGroup(WeaponSlots.MgGroup) == AmmoTable.OfItem("mag_rifle"), "la ametralladora usa la de fusil");
            check(AmmoTable.OfGroup(WeaponSlots.MeleeGroup) == null, "el cuerpo a cuerpo no tiene munición");
        }
    }
}
