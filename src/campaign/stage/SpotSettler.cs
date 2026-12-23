using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>Red de seguridad para puntos del guion dentro de un muro: los lleva al sitio pisable más cercano.</summary>
    internal sealed class SpotSettler
    {
        private const float NearPlayer = 60f;
        private const int RetryMs = 500;

        private readonly Dictionary<Vector3, Vector3> _cache = new Dictionary<Vector3, Vector3>();
        private readonly Dictionary<Vector3, int> _retry = new Dictionary<Vector3, int>();

        public Vector3 Settle(Vector3 at)
        {
            if (_cache.TryGetValue(at, out var done)) return done;
            // Lejos no hay colisión cargada con la que decidir.
            if (Game.Player.Character.Position.DistanceTo2D(at) > NearPlayer) return at;
            bool waiting = _retry.TryGetValue(at, out int next);
            if (waiting && Game.GameTime < next) return at;
            var up = new Vector3(0f, 0f, 0.5f);
            int interior = Indoors.At(at);
            var from = at;
            bool grounded = false;
            if (interior == 0 && Spawn.Ground(at, out var ground) && Math.Abs(ground.Z - at.Z) < 10f) { from = ground; grounded = true; }
            var safe = World.GetSafeCoordForPed(from, false, interior == 0 ? 16 : 0);
            if (safe == Vector3.Zero)
            {
                if (!waiting) StuckLog.Trace($"campaña: {Text(at)} sin sitio");
                _retry[at] = Game.GameTime + RetryMs;
                return at;
            }
            bool accepted = interior == 0
                ? safe.DistanceTo2D(at) <= 12f && Math.Abs(safe.Z - at.Z) <= 8f
                : safe.DistanceTo(at) <= 3f && Indoors.At(safe + up) == interior;
            var result = accepted ? safe : at;
            // Solo se mueve lo que está tapado: si desde el sitio seguro se ve el del guion, se queda el del guion.
            bool free = accepted && interior == 0 && grounded && Math.Abs(from.Z - safe.Z) < 1.5f
                && !World.Raycast(safe + new Vector3(0f, 0f, 1f), from + new Vector3(0f, 0f, 1f), IntersectFlags.Map).DidHit;
            if (free) result = from;
            StuckLog.Trace(free ? $"campaña: {Text(at)} libre, se respeta" : accepted
                ? $"campaña: {Text(at)} asentado en {Text(result)} a {result.DistanceTo(at):0.0} m"
                : $"campaña: {Text(at)} sin sitio (lo más cercano a {safe.DistanceTo(at):0.0} m)");
            _cache[at] = result;
            return result;
        }

        private static string Text(Vector3 at) => $"({at.X:0.0},{at.Y:0.0},{at.Z:0.0})";
    }
}
