using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Los disparos de los demás (bandidos, militares, policías, supervivientes, convoyes): quién tira ahora y desde dónde.
    /// La lista de armados se muestrea cada medio segundo; en cada fotograma solo se mira si esos disparan.
    /// </summary>
    internal sealed class Gunfights
    {
        private const int ScanMs = 500, ActiveMs = 5000, EmitMs = 1000, TraceMs = 10000;
        private const float Watch = 400f;

        private sealed class Shooter
        {
            public Ped Ped;
            public int Until, NextEmit;
        }

        private readonly List<Ped> _armed = new List<Ped>();
        private readonly Dictionary<int, Shooter> _active = new Dictionary<int, Shooter>();
        private int _nextScan, _nextTrace;

        public void Update(Ped player, NoiseSense noise)
        {
            if (Game.GameTime >= _nextScan)
            {
                _nextScan = Game.GameTime + ScanMs;
                Scan(player);
            }
            foreach (var ped in _armed)
                if (ped.Exists() && !ped.IsDead && ped.IsShooting) Fired(ped, noise);
        }

        private void Scan(Ped player)
        {
            _armed.Clear();
            var here = player.Position;
            foreach (var ped in World.GetAllPeds())
                if (ped != player && !ped.IsDead && ped.Position.DistanceTo(here) < Watch
                    && Function.Call<bool>(Hash.IS_PED_ARMED, ped, 4)) _armed.Add(ped);
            var old = new List<int>();
            foreach (var pair in _active)
                if (Game.GameTime >= pair.Value.Until || !pair.Value.Ped.Exists()) old.Add(pair.Key);
            foreach (var key in old) _active.Remove(key);
        }

        public void Fired(Ped ped, NoiseSense noise)
        {
            if (!_active.TryGetValue(ped.Handle, out var shooter)) _active[ped.Handle] = shooter = new Shooter { Ped = ped };
            shooter.Until = Game.GameTime + ActiveMs;
            if (Game.GameTime < shooter.NextEmit) return;
            shooter.NextEmit = Game.GameTime + EmitMs;
            noise.Emit(ped.Position, NoiseSettings.Gunfire, true);
            if (Game.GameTime < _nextTrace) return;
            _nextTrace = Game.GameTime + TraceMs;
            var at = ped.Position;
            Diagnostics.StuckLog.Trace($"tiroteo ajeno en ({at.X:0},{at.Y:0},{at.Z:0}), {_active.Count} tiradores: los infectados van a por ellos");
        }

        /// <summary>El tirador vivo más cercano que se oye desde ahí; el que ya se persigue se mantiene.</summary>
        public Ped Nearest(Vector3 listener, bool night, Ped current)
        {
            float reach = NoiseSettings.Gunfire * (night ? NoiseSettings.NightCarry : 1f), best = float.MaxValue;
            Ped found = null;
            foreach (var shooter in _active.Values)
            {
                var ped = shooter.Ped;
                if (Game.GameTime >= shooter.Until || !ped.Exists() || ped.IsDead) continue;
                var at = ped.Position;
                float distance = listener.DistanceTo(at);
                if (distance > reach || SafeZones.Contains(at) || !Acoustics.Carries(at, listener)) continue;
                if (current != null && ped == current) return ped;
                if (distance < best) { best = distance; found = ped; }
            }
            return found;
        }
    }
}
