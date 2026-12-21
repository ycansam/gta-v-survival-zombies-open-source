using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Scenario
{
    /// <summary>
    /// Reparte motos rotas por arcenes y calles: el mapa se divide en celdas y, de forma determinista, algunas llevan una moto
    /// junto a la carretera más cercana. Solo apunta sitios en <see cref="ScenicCars"/>, que respeta sus topes y las reglas de lo movido.
    /// </summary>
    internal static class AbandonedBikes
    {
        /// <summary>Lado de la celda en metros.</summary>
        public const float Cell = 80f;
        /// <summary>Probabilidad de que una celda tenga una moto.</summary>
        public const double CellChance = 0.22;
        /// <summary>Alcance en celdas alrededor del jugador.</summary>
        private const int Range = 3;
        private const int TickMs = 1500, MaxNewPerTick = 3, MaxDone = 4000;
        private const float RoadSideMin = 3.2f, RoadSideMax = 5.5f;

        private static readonly HashSet<long> Done = new HashSet<long>();
        private static int _next;

        public static void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + TickMs;
            if (Done.Count > MaxDone) Done.Clear();
            int cx = (int)Math.Floor(player.Position.X / Cell), cy = (int)Math.Floor(player.Position.Y / Cell), added = 0;
            for (int dx = -Range; dx <= Range && added < MaxNewPerTick; dx++)
                for (int dy = -Range; dy <= Range && added < MaxNewPerTick; dy++)
                {
                    long key = ((long)(cx + dx) << 32) ^ (uint)(cy + dy);
                    if (!Done.Add(key)) continue;
                    added++;
                    Place(cx + dx, cy + dy, player.Position.Z);
                }
        }

        public static void Clear() => Done.Clear();

        private static void Place(int cellX, int cellY, float z)
        {
            var random = new Random(cellX * 73856093 ^ cellY * 19349663 ^ 0x5bd1);
            if (random.NextDouble() >= CellChance) return;
            float x = (cellX + (float)random.NextDouble()) * Cell, y = (cellY + (float)random.NextDouble()) * Cell;
            var position = new OutputArgument();
            var heading = new OutputArgument();
            if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, x, y, z, position, heading, 1, 3.0f, 0f)) return;
            var node = position.GetResult<Vector3>();
            float road = heading.GetResult<float>();
            var across = Roads.Across(road);
            float side = (random.Next(2) == 0 ? -1f : 1f) * (RoadSideMin + (float)random.NextDouble() * (RoadSideMax - RoadSideMin));
            // Casi siempre siguiendo la calle; alguna atravesada, como si hubiera derrapado.
            float turn = random.Next(100) < 25 ? 90f + random.Next(-30, 30) : random.Next(-20, 20);
            ScenicCars.OfferCar(node + across * side, road + turn, ScenicCars.BikeKind, 0, null);
        }
    }
}
