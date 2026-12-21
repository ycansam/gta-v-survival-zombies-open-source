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
        private const int EveryMs = 1500, MaxPerFrame = 6;

        private static readonly HashSet<string> Industrial = new HashSet<string> { "DOCKS", "TERMINA", "ELYSIAN", "ZP_ORT", "CYPRE", "LMESA", "HAWICK" };
        private static readonly HashSet<string> Downtown = new HashSet<string> { "DOWNT", "DTVINE", "LEGSQU", "MORN", "WVINE", "ROCKF", "BURTON", "PBOX" };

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
        private readonly HashSet<string> _visited = new HashSet<string>();
        private int _next;

        public AreaLoot(WorldItems items) => _items = items;

        public int Seed { get; set; }
        public int Cells => _visited.Count;

        public string SaveLine => "cells=" + string.Join(",", _visited);

        public void Restore(IEnumerable<string> keys)
        {
            foreach (var key in keys) _visited.Add(key);
        }

        public void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EveryMs;
            if (SafeZones.Contains(player.Position)) return;
            Special_(player.Position);
            int budget = MaxPerFrame;
            int minX = (int)Math.Floor((player.Position.X - LookAhead) / CellSize), maxX = (int)Math.Floor((player.Position.X + LookAhead) / CellSize);
            int minY = (int)Math.Floor((player.Position.Y - LookAhead) / CellSize), maxY = (int)Math.Floor((player.Position.Y + LookAhead) / CellSize);
            for (int cx = minX; cx <= maxX && budget > 0; cx++)
                for (int cy = minY; cy <= maxY && budget > 0; cy++)
                {
                    string key = cx + "_" + cy;
                    if (_visited.Contains(key)) continue;
                    _visited.Add(key);
                    Fill(cx, cy);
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
                if (_visited.Contains(key) || at.DistanceTo2D(player) > 80f) continue;
                _visited.Add(key);
                var rng = new Random(unchecked(Seed * 31 + i * 7919));
                var local = new LootRoller(() => rng.NextDouble());
                for (int n = 0; n < site.Items; n++)
                {
                    var stack = local.Roll(site.Place, 0.5f);
                    if (stack == null) continue;
                    var spot = at + new Vector3((float)(rng.NextDouble() - 0.5) * 14f, (float)(rng.NextDouble() - 0.5) * 14f, 0f);
                    var safe = World.GetSafeCoordForPed(spot, false, 16);
                    if (safe != Vector3.Zero) _items.Drop(stack, safe);
                }
            }
        }

        private void Fill(int cx, int cy)
        {
            var rng = new Random(unchecked(Seed * 73856093 ^ cx * 19349663 ^ cy * 83492791));
            if (rng.NextDouble() > 0.45) return;
            var centre = new Vector3((cx + 0.5f) * CellSize, (cy + 0.5f) * CellSize, 0f);
            if (SafeZones.Contains(centre)) return;
            var place = PlaceAt(centre, rng);
            float quality = place == LootPlace.Military ? 0.9f : 0.2f;
            var local = new LootRoller(() => rng.NextDouble());
            int count = 1 + (rng.NextDouble() < 0.3 ? 1 : 0);
            for (int i = 0; i < count; i++)
            {
                var stack = local.Roll(place, quality);
                if (stack == null) continue;
                var spot = centre + new Vector3((float)(rng.NextDouble() - 0.5) * CellSize, (float)(rng.NextDouble() - 0.5) * CellSize, 0f);
                var safe = World.GetSafeCoordForPed(spot, false, 16);
                if (safe == Vector3.Zero || SafeZones.Contains(safe)) continue;
                _items.Drop(stack, safe);
            }
        }

        private static LootPlace PlaceAt(Vector3 at, Random rng)
        {
            string zone = Function.Call<string>(Hash.GET_NAME_OF_ZONE, at.X, at.Y, 50f) ?? "";
            if (zone == "ARMYB") return LootPlace.Military;
            LootPlace[] pool;
            if (Industrial.Contains(zone)) pool = new[] { LootPlace.Workshop, LootPlace.Garage, LootPlace.Truck, LootPlace.Workshop, LootPlace.Office };
            else if (Downtown.Contains(zone)) pool = new[] { LootPlace.Office, LootPlace.Shop, LootPlace.Supermarket, LootPlace.Pharmacy, LootPlace.Home };
            else pool = new[] { LootPlace.Home, LootPlace.Home, LootPlace.Home, LootPlace.Garage, LootPlace.Shop };
            return pool[rng.Next(pool.Length)];
        }
    }
}
