using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Items
{
    /// <summary>
    /// Botín repartido por todo el mapa y creado por proximidad: el mundo se divide en celdas de 50 m
    /// y, la primera vez que el jugador se acerca a una, esa celda decide (con una semilla fija de la
    /// partida) qué deja en el suelo. La celda queda apuntada: no se repite ni al alejarse ni al cargar.
    /// Sustituye a los interiores que el juego no deja abrir: casas, oficinas o talleres dejan sus cosas fuera.
    /// </summary>
    internal sealed class AreaLoot
    {
        private const float CellSize = 50f, LookAhead = 90f;
        private const int EveryMs = 1500;

        private static readonly HashSet<string> Industrial = new HashSet<string> { "DOCKS", "TERMINA", "ELYSIAN", "ZP_ORT", "CYPRE", "LMESA", "HAWICK" };
        private static readonly HashSet<string> Residential = new HashSet<string> { "VINE", "DAVIS", "CHAMH", "STAD", "RICHM", "VESP", "VCANA", "BEACH", "DELBE", "PBLUFF", "MIRR", "EAST_V", "BANNING", "STRAW", "RANCHO", "GOLF", "HAWICK", "KOREAT", "MOVIE", "CHIL", "PALHIGH", "SANDY", "PALETO", "GRAPES", "HARMO", "RGLEN", "GALLI", "DELSOL", "LAGO", "WVINE", "ROCKF" };
        private static readonly HashSet<string> Downtown = new HashSet<string> { "DOWNT", "DTVINE", "LEGSQU", "MORN", "WVINE", "ROCKF", "BURTON", "PBOX" };

        private static readonly HashSet<string> Luxury = new HashSet<string> { "RICHM", "ROCKF", "CHIL", "GOLF" };

        // Subterráneos y estaciones: coordenadas aproximadas (entradas de metro, desagües y túneles); lo suyo se deja fuera, en la boca.
        private static readonly (string Name, float X, float Y, float Z, LootPlace Place, int Items)[] Special =
        {
            ("alcantarilla del río de Los Santos", 1230f, -1600f, 30f, LootPlace.Workshop, 5),
            ("alcantarilla de Davis", 80f, -1750f, 29f, LootPlace.Garage, 4),
            ("túnel de Del Perro", -1480f, -620f, 30f, LootPlace.CarCivil, 4),
            ("túnel de la autopista del puerto", 1100f, -3000f, 6f, LootPlace.Truck, 5),
            ("metro de Pillbox Hill", -217f, -1032f, 30f, LootPlace.Shop, 4),
            ("metro de Little Seoul", -495f, -680f, 33f, LootPlace.Office, 4),
            ("metro de Strawberry", 265f, -1204f, 29f, LootPlace.Shop, 4),
            ("estación de tren de Davis Quartz", 2610f, 1750f, 25f, LootPlace.Truck, 5),
            ("estación de carga de Cypress", 760f, -2230f, 30f, LootPlace.Truck, 5),
            ("bunker de drenaje de Zancudo", -1900f, 2900f, 32f, LootPlace.Military, 4),
        };

        private readonly WorldItems _items;
        private readonly CellMemory _cells = new CellMemory(() => Game.GameTime / 1000);
        private readonly RareLedger _rares = new RareLedger(() => Game.GameTime / 1000);
        private readonly Func<Vector3, int> _infected;
        private int _next;

        /// <param name="infected">Cuántos infectados hay alrededor de un punto: donde hay más, se encuentra algo mejor.</param>
        public AreaLoot(WorldItems items, Func<Vector3, int> infected)
        {
            _items = items;
            _infected = infected;
        }

        public int Seed { get; set; }
        public int Cells => _cells.Count;

        public string SaveLine => _cells.SaveLine;
        public string RareLine => _rares.SaveLine;

        public void Restore(IEnumerable<string> cells, IEnumerable<string> rares)
        {
            _cells.Load(cells);
            _rares.Load(rares);
        }

        /// <summary>Marca en el mapa un escondite aún sin visitar; falso si no queda ninguno.</summary>
        public bool RevealHidden()
        {
            for (int i = 0; i < Special.Length; i++)
            {
                if (_cells.Known("s" + i) || _revealed.Contains(i)) continue;
                _revealed.Add(i);
                var blip = World.CreateBlip(new Vector3(Special[i].X, Special[i].Y, Special[i].Z));
                blip.Color = BlipColor.Yellow;
                blip.Name = "Escondite: " + Special[i].Name;
                UltimoRefugio.Ui.Notices.Info("El mapa señala: " + Special[i].Name + ".");
                return true;
            }
            return false;
        }

        private readonly HashSet<int> _revealed = new HashSet<int>();

        public void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EveryMs;
            if (SafeZones.Contains(player.Position)) return;
            Special_(player.Position);
            int budget = LootSettings.AreaCellsPerPass;
            int minX = (int)Math.Floor((player.Position.X - LookAhead) / CellSize), maxX = (int)Math.Floor((player.Position.X + LookAhead) / CellSize);
            int minY = (int)Math.Floor((player.Position.Y - LookAhead) / CellSize), maxY = (int)Math.Floor((player.Position.Y + LookAhead) / CellSize);
            for (int cx = minX; cx <= maxX && budget > 0; cx++)
                for (int cy = minY; cy <= maxY && budget > 0; cy++)
                {
                    string key = cx + "_" + cy;
                    if (!_cells.Claim(key, out int cycle)) continue;
                    Fill(cx, cy, cycle);
                    budget--;
                }
        }

        // Lugares ocultos: cada uno deja su botín una sola vez al acercarse.
        private void Special_(Vector3 player)
        {
            for (int i = 0; i < Special.Length; i++)
            {
                var site = Special[i];
                var at = new Vector3(site.X, site.Y, site.Z);
                string key = "s" + i;
                // Los lugares ocultos se reponen como las celdas, si no queda nada de la vez anterior.
                if (at.DistanceTo2D(player) > 80f || !_cells.Claim(key, out int cycle) || cycle > 0 && _items.AnyNear(at, 12f)) continue;
                var rng = new Random(unchecked(Seed * 31 + i * 7919 + cycle * 40503));
                var local = new LootRoller(() => rng.NextDouble());
                for (int n = 0; n < site.Items; n++)
                {
                    var stack = local.Roll(site.Place, 0.5f);
                    if (stack == null) continue;
                    var spot = at + new Vector3((float)(rng.NextDouble() - 0.5) * 14f, (float)(rng.NextDouble() - 0.5) * 14f, 0f);
                    var safe = World.GetSafeCoordForPed(spot, false, 16);
                    if (safe != Vector3.Zero && Allowed(stack, "oculto" + i)) _items.Drop(stack, safe);
                }
            }
        }

        private void Fill(int cx, int cy, int cycle)
        {
            // Semilla determinista por celda, partida y reposición.
            var rng = new Random(unchecked(Seed * 73856093 ^ cx * 19349663 ^ cy * 83492791 ^ cycle * 40503));
            var centre = new Vector3((cx + 0.5f) * CellSize, (cy + 0.5f) * CellSize, 0f);
            // Si sigue habiendo cosas de antes, no se amontonan más.
            if (SafeZones.Contains(centre) || cycle > 0 && _items.AnyNear(centre, CellSize * 0.75f)) return;
            var zone = ZoneAt(centre);
            var site = LootSites.At(centre);
            double chance = site != null ? 0.95 : Math.Min(0.95, LootSettings.AreaCellChance * LootSettings.AreaDensity * ZoneProfile.Density(zone) * LootTuning.Get("zona_", zone));
            if (rng.NextDouble() > chance) return;
            var pool = ZoneProfile.Places(zone);
            var place = site ?? pool[rng.Next(pool.Length)];
            float quality = site != null ? 0.2f : ZoneProfile.Quality(zone);
            if (_infected(centre) >= BalanceSettings.InfestedCount) quality = Math.Min(1f, quality + BalanceSettings.InfestedQuality);
            var local = new LootRoller(() => rng.NextDouble());
            int count = 1;
            while (count < LootSettings.AreaMaxPerCell && rng.NextDouble() < 0.3 * LootSettings.AreaDensity * ZoneProfile.Density(zone)) count++;
            string district = District(centre);
            for (int i = 0; i < count; i++)
            {
                var stack = local.Roll(place, quality);
                if (stack == null) continue;
                var spot = centre + new Vector3((float)(rng.NextDouble() - 0.5) * CellSize, (float)(rng.NextDouble() - 0.5) * CellSize, 0f);
                var safe = World.GetSafeCoordForPed(spot, false, 16);
                if (safe == Vector3.Zero || SafeZones.Contains(safe) || !Allowed(stack, district)) continue;
                _items.Drop(stack, safe);
            }
        }

        private bool Allowed(ItemStack stack, string zone) => !RareLedger.IsRare(stack) || _rares.TryTake(zone);

        private static string District(Vector3 at) => Function.Call<string>(Hash.GET_NAME_OF_ZONE, at.X, at.Y, 50f) ?? "";

        private static ZoneKind ZoneAt(Vector3 at)
        {
            string zone = District(at);
            if (zone == "ARMYB") return ZoneKind.Military;
            if (Interiors.InteriorSites.All.Any(s => s.Loot == LootKind.Hospital && s.Inside.DistanceTo2D(at) < 150f)) return ZoneKind.Medical;
            if (Luxury.Contains(zone)) return ZoneKind.Luxury;
            if (Industrial.Contains(zone)) return ZoneKind.Industrial;
            if (Downtown.Contains(zone)) return ZoneKind.Commercial;
            bool city = Residential.Contains(zone);
            bool road = Function.Call<bool>(Hash.IS_POINT_ON_ROAD, at.X, at.Y, 50f, 0);
            if (road && !city) return ZoneKind.Road;
            return city ? ZoneKind.Residential : ZoneKind.Rural;
        }
    }
}
