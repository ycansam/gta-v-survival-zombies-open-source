using System;
using System.Linq;

namespace UltimoRefugio.Items
{
    /// <summary>Afina el lugar de botín según el nombre de la habitación del interior.</summary>
    internal static class RoomPlaces
    {
        public static LootPlace For(LootPlace place, string room)
        {
            string name = room ?? "";
            bool Has(params string[] words) => words.Any(w => name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);
            if (place == LootPlace.Police)
            {
                if (Has("armour", "armory")) return LootPlace.Armory;
                if (Has("locker", "change")) return LootPlace.Locker;
                return place;
            }
            if (place == LootPlace.Military)
            {
                if (Has("armour", "armory")) return LootPlace.MilArmory;
                if (Has("bed", "bunk_", "bunks")) return LootPlace.MilBarracks;
                if (Has("hang", "storage", "garage", "modroom")) return LootPlace.MilDepot;
                if (Has("office", "study")) return LootPlace.MilOffice;
                return place;
            }
            if (place == LootPlace.Home || place == LootPlace.Motel)
            {
                if (Has("kitch")) return LootPlace.Kitchen;
                if (Has("bath", "toilet", "shower")) return LootPlace.Bathroom;
                if (Has("bed")) return LootPlace.Bedroom;
            }
            return Has("changerm", "locker") ? LootPlace.Locker : place;
        }
    }
}
