using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Config;

namespace UltimoRefugio.Events.Bandits.Census
{
    /// <summary>
    /// Los bandidos de todo el mapa: unos <see cref="BanditSettings.Population"/>, en grupos separados. Los muertos no vuelven;
    /// de vez en cuando llega un grupo nuevo lejos del jugador.
    /// </summary>
    internal sealed class BanditCensus
    {
        private const int Candidates = 3;

        private readonly BanditSite[] _sites;
        private readonly Random _random;
        private readonly Func<BanditSite, int> _danger;
        private readonly List<BanditGroupEntry> _groups = new List<BanditGroupEntry>();
        private int _nextId = 1, _nextRefill;

        /// <param name="danger">Bandidos de más que admite un grupo en ese sitio.</param>
        public BanditCensus(BanditSite[] sites, Random random, Func<BanditSite, int> danger = null)
        {
            _sites = sites;
            _random = random;
            _danger = danger ?? (_ => 0);
        }

        public IReadOnlyList<BanditGroupEntry> Groups => _groups;

        public int Total => _groups.Sum(g => g.Size);

        /// <summary>Falso hasta que se reparte o se carga: un censo vacío pero ya repartido no se vuelve a llenar de golpe.</summary>
        public bool Ready { get; set; }

        public void Clear()
        {
            _groups.Clear();
            _nextId = 1;
            _nextRefill = 0;
            Ready = false;
        }

        public BanditGroupEntry Find(int id) => _groups.FirstOrDefault(g => g.Id == id);

        public BanditGroupEntry Add(BanditGroupEntry group)
        {
            if (group.Id <= 0) group.Id = _nextId;
            _nextId = Math.Max(_nextId, group.Id + 1);
            _groups.Add(group);
            return group;
        }

        /// <summary>Cuántos quedan vivos; a cero, el grupo desaparece.</summary>
        public void Report(BanditGroupEntry group, int alive)
        {
            group.Size = Math.Max(0, alive);
            if (group.Size == 0) _groups.Remove(group);
        }

        /// <summary>Reparte hasta completar la población, contando los grupos que ya haya.</summary>
        public void Populate(float playerX, float playerY)
        {
            Ready = true;
            while (Total < BanditSettings.Population - 1)
                if (!Spawn(playerX, playerY, BanditSettings.InitialMinDistance, false)) break;
        }

        /// <summary>Milisegundos de juego que faltan para el siguiente grupo (0: no falta ninguno).</summary>
        public int RefillIn(int now) => _nextRefill == 0 ? 0 : Math.Max(0, _nextRefill - now);

        public void Resume(int now, int remaining) => _nextRefill = now + (remaining > 0 ? remaining : BanditSettings.RefillMs);

        /// <summary>Como mucho un grupo por intervalo, y solo si faltan bandidos.</summary>
        public bool Refill(int now, float playerX, float playerY)
        {
            bool missing = Total <= BanditSettings.Population - BanditSettings.GroupMin;
            // El reloj solo corre mientras faltan.
            if (!Ready || !missing) { _nextRefill = 0; return false; }
            if (_nextRefill == 0) _nextRefill = now + BanditSettings.RefillMs;
            if (now < _nextRefill) return false;
            _nextRefill = now + BanditSettings.RefillMs;
            return Spawn(playerX, playerY, BanditSettings.RefillMinDistance, true);
        }

        /// <summary>Lleva el grupo a otro sitio (el suyo ha quedado dentro de una zona segura).</summary>
        public void Relocate(BanditGroupEntry group, float playerX, float playerY)
        {
            var site = PickSite(playerX, playerY, BanditSettings.RefillMinDistance, group);
            if (site is BanditSite s) Move(group, s);
        }

        private static void Move(BanditGroupEntry group, BanditSite site)
        {
            group.X = site.X;
            group.Y = site.Y;
            group.Z = site.Z;
        }

        private bool Spawn(float playerX, float playerY, float minDistance, bool refill)
        {
            var site = PickSite(playerX, playerY, minDistance, null);
            if (!(site is BanditSite s)) return false;
            int missing = BanditSettings.Population - Total;
            int rarity = RollRarity();
            int size = Math.Min(BanditSettings.GroupMax, Between(BanditSettings.SizeMin[rarity], BanditSettings.SizeMax[rarity]) + _danger(s));
            size = Math.Min(size, missing);
            // Al repartir no se deja un resto de uno, que no daría para otro grupo.
            if (!refill && missing - size == 1) size += size < BanditSettings.GroupMax ? 1 : -1;
            var group = new BanditGroupEntry { Size = size, Rarity = rarity, Heading = _random.Next(0, 360) };
            Move(group, s);
            if (_random.Next(0, 100) < BanditSettings.VehicleChance[rarity])
            {
                group.Cars = Math.Min(BanditSettings.VehicleMax[rarity], Math.Max(1, (size + 3) / 4));
                group.Patrol = _random.Next(0, 100) >= BanditSettings.ChaseChance[rarity];
            }
            else group.Patrol = _random.Next(0, 100) >= BanditSettings.AmbushChance;
            Add(group);
            return true;
        }

        private int RollRarity()
        {
            int roll = _random.Next(0, BanditSettings.RarityWeight.Sum());
            for (int i = 0; i < BanditSettings.RarityWeight.Length; i++)
            {
                roll -= BanditSettings.RarityWeight[i];
                if (roll < 0) return i;
            }
            return 0;
        }

        private int Between(int min, int max) => _random.Next(min, max + 1);

        /// <summary>De varios sitios válidos al azar, el más apartado de los demás grupos: así se reparten por todo el mapa.</summary>
        private BanditSite? PickSite(float playerX, float playerY, float minDistance, BanditGroupEntry moving)
        {
            var valid = _sites.Where(s => Distance(s, playerX, playerY) >= minDistance
                && _groups.All(g => g == moving || Distance(s, g.X, g.Y) >= BanditSettings.GroupSeparation)).ToList();
            BanditSite? best = null;
            float bestGap = -1f;
            for (int i = 0; i < Candidates && valid.Count > 0; i++)
            {
                var site = valid[_random.Next(0, valid.Count)];
                float gap = _groups.Count == 0 ? 0f : _groups.Min(g => Distance(site, g.X, g.Y));
                if (gap <= bestGap) continue;
                best = site;
                bestGap = gap;
            }
            return best;
        }

        private static float Distance(BanditSite site, float x, float y)
        {
            float dx = site.X - x, dy = site.Y - y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
