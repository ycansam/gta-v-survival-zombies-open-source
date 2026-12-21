using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Scenario
{
    /// <summary>
    /// Zonas de accidente y abandono junto a las carreteras: por celdas, de forma determinista (misma semilla = mismo mapa), cada
    /// celda puede llevar una escena (choque en el arcén, camión cruzado, fila de coches abandonados, camión y coche volcados).
    /// La densidad cambia por región (bloques grandes) y las escenas nunca cruzan toda la calzada ni van en autopistas (esas son de
    /// <see cref="Jams"/>). Solo apunta sitios en <see cref="ScenicCars"/>, que respeta sus topes, huecos y colisiones.
    /// </summary>
    internal static class RoadScenes
    {
        /// <summary>Lado de la celda en metros.</summary>
        public const float Cell = 120f;
        /// <summary>Probabilidad base de que una celda tenga escena (se multiplica por la región).</summary>
        public const double CellChance = 0.30;
        /// <summary>Lado de los bloques de región en metros.</summary>
        private const float Region = 1400f;
        private const int Range = 3, TickMs = 1700, MaxNewPerTick = 3, MaxDone = 4000;

        private static readonly HashSet<long> Done = new HashSet<long>();
        private static int _next;

        public static void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + TickMs;
            int cx = (int)Math.Floor(player.Position.X / Cell), cy = (int)Math.Floor(player.Position.Y / Cell), added = 0;
            // Las celdas que quedan atrás se olvidan (ScenicCars ya soltó sus sitios a 450 m): al volver se apuntan de nuevo, igual que antes.
            Done.RemoveWhere(k => Math.Abs((int)(k >> 32) - cx) > Range + 1 || Math.Abs((int)(uint)k - cy) > Range + 1);
            if (Done.Count > MaxDone) Done.Clear();
            for (int dx = -Range; dx <= Range && added < MaxNewPerTick; dx++)
                for (int dy = -Range; dy <= Range && added < MaxNewPerTick; dy++)
                {
                    long key = ((long)(cx + dx) << 32) ^ (uint)(cy + dy);
                    if (Done.Contains(key)) continue;
                    added++;
                    // Sin nodo de carretera cargado aún, la celda se reintenta en el siguiente paso.
                    if (Place(cx + dx, cy + dy, player.Position.Z)) Done.Add(key);
                }
        }

        public static void Clear() => Done.Clear();

        // 0.5 a 1.7 según la región: hay comarcas casi limpias y otras con muchos accidentes.
        private static double Density(float x, float y)
        {
            int rx = (int)Math.Floor(x / Region), ry = (int)Math.Floor(y / Region);
            return 0.5 + new Random(rx * 73856093 ^ ry * 19349663 ^ 0x2f1d).NextDouble() * 1.2;
        }

        /// <summary>Falso si aún no se puede decidir (nodo de carretera sin cargar).</summary>
        private static bool Place(int cellX, int cellY, float z)
        {
            var random = new Random(cellX * 83492791 ^ cellY * 19349663 ^ 0x7a31);
            float x = (cellX + (float)random.NextDouble()) * Cell, y = (cellY + (float)random.NextDouble()) * Cell;
            if (random.NextDouble() >= CellChance * Density(x, y)) return true;
            var position = new OutputArgument();
            var heading = new OutputArgument();
            if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, x, y, z, position, heading, 1, 3.0f, 0f)) return false;
            var node = position.GetResult<Vector3>();
            if (Wrecks.OnHighway(node)) return true;
            float road = heading.GetResult<float>();
            var across = Roads.Across(road);
            var along = Roads.Along(road);
            float side = random.Next(2) == 0 ? -1f : 1f;
            int scene = random.Next(100);
            if (scene < 35) Crash(node, road, across, along, side, random);
            else if (scene < 60) Crossed(node, road, across, side, random);
            else if (scene < 85) Line(node, road, across, along, side, random);
            else Pileup(node, road, across, along, side, random);
            return true;
        }

        // Dos coches que chocaron: uno medio sobre el carril y otro en el arcén, torcidos. Una sola mano, nunca toda la calzada.
        private static void Crash(Vector3 node, float road, Vector3 across, Vector3 along, float side, Random r)
        {
            ScenicCars.OfferCar(node + across * side * (2.2f + (float)r.NextDouble()), road + r.Next(-35, 35), 0, 0, null);
            ScenicCars.OfferCar(node + across * side * (4.8f + (float)r.NextDouble()) + along * (6f + (float)r.NextDouble() * 3f), road + 90f + r.Next(-40, 40), 0, 0, null);
        }

        // Camión, furgón o autobús cruzado en el arcén, a veces con un coche empotrado contra él.
        private static void Crossed(Vector3 node, float road, Vector3 across, float side, Random r)
        {
            int kind = r.Next(100) < 25 ? 1 : 2;
            var at = node + across * side * (4.5f + (float)r.NextDouble() * 1.5f);
            ScenicCars.OfferCar(at, road + 90f + r.Next(-25, 25), kind, 0, null);
            if (r.Next(100) < 55) ScenicCars.OfferCar(at + Roads.Along(road) * 9f + across * -side * 1.5f, road + r.Next(-20, 20), 0, 0, null);
        }

        // Fila de coches abandonados en el arcén, como una evacuación que se detuvo.
        private static void Line(Vector3 node, float road, Vector3 across, Vector3 along, float side, Random r)
        {
            int count = r.Next(3, 6);
            float offset = 0f;
            for (int i = 0; i < count; i++)
            {
                int kind = r.Next(100) < 12 ? 2 : 0;
                ScenicCars.OfferCar(node + across * side * (3.6f + (float)r.NextDouble() * 0.8f) + along * offset, road + (r.Next(2) == 0 ? 0f : 180f) + r.Next(-12, 12), kind, 0, null);
                offset += kind == 2 ? 11f : 7.5f + (float)r.NextDouble() * 2f;
            }
        }

        // Camión atravesado a medias y dos turismos contra él: bloqueo parcial, con carril libre en el otro lado.
        private static void Pileup(Vector3 node, float road, Vector3 across, Vector3 along, float side, Random r)
        {
            ScenicCars.OfferCar(node + across * side * 2.6f, road + 55f + r.Next(-15, 15) * side, 2, 0, null);
            for (int i = 0; i < 2; i++)
                ScenicCars.OfferCar(node + across * side * (3.5f + i * 2f) + along * (-8f - i * 6.5f), road + r.Next(-25, 25), 0, 0, null);
        }
    }
}
