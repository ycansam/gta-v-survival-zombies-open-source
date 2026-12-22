using System;
using GTA;

namespace UltimoRefugio.Items
{
    /// <summary>Qué arma sale cuando el sorteo de un lugar da la categoría Arma (datos puros).</summary>
    internal static class WeaponLoot
    {
        private static readonly uint[] Civil = { (uint)WeaponHash.Pistol, (uint)WeaponHash.Bat, (uint)WeaponHash.Crowbar };
        private static readonly uint[] Police =
            { (uint)WeaponHash.Nightstick, (uint)WeaponHash.Nightstick, (uint)WeaponHash.Pistol, (uint)WeaponHash.Pistol, (uint)WeaponHash.PumpShotgun };
        private static readonly uint[] Military =
            { (uint)WeaponHash.Pistol, (uint)WeaponHash.CarbineRifle, (uint)WeaponHash.AssaultRifle, (uint)WeaponHash.SpecialCarbine };

        public static uint Pick(LootPlace place, Func<double> random)
        {
            uint[] list = Civil;
            switch (place)
            {
                case LootPlace.Police: case LootPlace.Government: case LootPlace.CarPolice: list = Police; break;
                case LootPlace.Military: case LootPlace.Bunker: case LootPlace.Soldier: case LootPlace.CarMilitary: list = Military; break;
            }
            return list[Math.Min(list.Length - 1, (int)(random() * list.Length))];
        }

        /// <summary>Casi siempre descargada, como las de los búnkeres.</summary>
        public static int Ammo(Func<double> random) => random() < 0.8 ? 0 : 12;
    }
}
