using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Math;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Resources;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Memory
{
    /// <summary>Barrios donde no llegó el desastre: sin restos, coches enteros y provisiones.</summary>
    internal sealed class ForgottenZones
    {
        private const float Cell = 300f;
        private const int Percent = 18, FirstKey = 1000;

        private readonly HashSet<int> _stocked = new HashSet<int>();
        private int _inside = -1;

        /// <summary>Distingue una partida de otra; con la misma, el mundo sale igual.</summary>
        public int Seed { get; set; }

        public bool Contains(Vector3 point) => IsForgotten((int)Math.Floor(point.X / Cell), (int)Math.Floor(point.Y / Cell));

        public void Update(Vector3 player, Scavenging scavenging)
        {
            int cx = (int)Math.Floor(player.X / Cell), cy = (int)Math.Floor(player.Y / Cell);
            for (int x = cx - 1; x <= cx + 1; x++)
            for (int y = cy - 1; y <= cy + 1; y++)
                if (IsForgotten(x, y)) Stock(x, y, scavenging);

            int here = IsForgotten(cx, cy) ? Key(cx, cy) : -1;
            if (here >= 0 && here != _inside) UltimoRefugio.Ui.Notices.Info("Zona olvidada: aquí parece que no ha pasado nada.");
            _inside = here;
        }

        private static int Key(int x, int y) => FirstKey + (x + 30) * 100 + (y + 30);

        private bool IsForgotten(int x, int y)
        {
            if (Mix(x, y) % 100 >= Percent) return false;
            var center = new Vector3((x + 0.5f) * Cell, (y + 0.5f) * Cell, 0f);
            // Junto a bases, controles y puntos calientes sí que pasó de todo.
            return !OutpostSettings.All.Select(o => o.Position).Concat(WorldSettings.Hotspots).Concat(WorldSettings.Roadblocks)
                .Any(p => p.DistanceTo2D(center) < Cell * 0.7f);
        }

        private int Mix(int x, int y) =>
            (int)(unchecked((uint)(Seed ^ x * 73856093 ^ y * 19349663) * 2654435761u) >> 8);

        private void Stock(int x, int y, Scavenging scavenging)
        {
            if (_stocked.Contains(Key(x, y))) return;
            var center = new Vector3((x + 0.5f) * Cell, (y + 0.5f) * Cell, 30f);
            // Sin calle cercana cargada se reintenta más tarde; en mitad del mar nunca habrá.
            if (!Spawn.Road(center, out var road, out _) || road.DistanceTo2D(center) > Cell / 2f) return;
            _stocked.Add(Key(x, y));
            var kinds = new[] { LootKind.Comida, LootKind.Comida, LootKind.Comida, LootKind.Medicinas, LootKind.Materiales };
            scavenging.AddZone(Key(x, y), new LootZone(kinds[Mix(y, x) % kinds.Length], road.X + 6f, road.Y + 6f, road.Z));
        }
    }
}
