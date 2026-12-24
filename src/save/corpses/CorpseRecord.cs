using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Items;
using UltimoRefugio.Saves.Roster;

namespace UltimoRefugio.Saves.Corpses
{
    /// <summary>Un cadáver guardado: quién era, dónde quedó y lo que aún se le puede quitar. Sin tipos del juego.</summary>
    internal sealed class CorpseRecord
    {
        private const int Parts = 10, WithId = 11, Bandit = 1, Searched = 2, Rewarded = 4;

        /// <summary>Id propio; las partidas antiguas no lo traen.</summary>
        public string Id = PersistentId.New('c');
        public int Model, AgeSeconds;
        public float X, Y, Z, Heading;
        public bool IsBandit, WasSearched, WasRewarded;
        public readonly List<ItemStack> Items = new List<ItemStack>();
        /// <summary>Armas del botín, con su munición.</summary>
        public readonly List<(uint Weapon, int Ammo)> Guns = new List<(uint, int)>();
        /// <summary>Armas que llevaba encima y nadie le ha quitado.</summary>
        public readonly List<uint> Carried = new List<uint>();

        public string Write()
        {
            int flags = (IsBandit ? Bandit : 0) | (WasSearched ? Searched : 0) | (WasRewarded ? Rewarded : 0);
            return string.Join(";", Model.ToString(), Field.F(X), Field.F(Y), Field.F(Z), Field.F(Heading), AgeSeconds.ToString(),
                flags.ToString(), string.Join("~", Items.Select(ItemSerializer.Write)),
                string.Join("~", Guns.Select(g => g.Weapon + "/" + g.Ammo)), string.Join("~", Carried), Id);
        }

        /// <summary>Nulo si la entrada está dañada.</summary>
        public static CorpseRecord Read(string text)
        {
            var p = text.Split(';');
            if (p.Length != Parts && p.Length != WithId || Field.Int(p[0]) == 0) return null;
            int flags = Field.Int(p[6]);
            var record = new CorpseRecord
            {
                Model = Field.Int(p[0]), X = Field.Float(p[1]), Y = Field.Float(p[2]), Z = Field.Float(p[3]),
                Heading = Field.Float(p[4]), AgeSeconds = Math.Max(0, Field.Int(p[5])),
                IsBandit = (flags & Bandit) != 0, WasSearched = (flags & Searched) != 0, WasRewarded = (flags & Rewarded) != 0,
            };
            if (p.Length == WithId) record.Id = p[10];
            foreach (var entry in List(p[7]))
                if (ItemSerializer.Read(entry) is ItemStack stack) record.Items.Add(stack);
            foreach (var gun in List(p[8]).Select(e => e.Split('/')))
                if (gun.Length == 2 && uint.TryParse(gun[0], out uint weapon)) record.Guns.Add((weapon, Field.Int(gun[1])));
            foreach (var entry in List(p[9]))
                if (uint.TryParse(entry, out uint weapon)) record.Carried.Add(weapon);
            return record;
        }

        /// <summary>Los <paramref name="max"/> más cercanos dentro del radio: el tope de lo que se guarda.</summary>
        public static List<T> Nearest<T>(IEnumerable<T> all, Func<T, float> distance, int max, float radius) =>
            all.Select(c => (Item: c, Distance: distance(c))).Where(c => c.Distance <= radius)
                .OrderBy(c => c.Distance).Take(max).Select(c => c.Item).ToList();

        private static string[] List(string text) => text.Split(new[] { '~' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
