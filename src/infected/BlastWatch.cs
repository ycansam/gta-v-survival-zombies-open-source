using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Infected
{
    /// <summary>Explosiones ruidosas cerca del jugador, con su sitio.</summary>
    internal sealed class BlastWatch
    {
        // Sin las que no atruenan (cóctel, vapor, llamas, bengalas, balas…).
        private static readonly ExplosionType[] Noisy =
        {
            ExplosionType.Grenade, ExplosionType.GrenadeL, ExplosionType.StickyBomb, ExplosionType.Rocket,
            ExplosionType.TankShell, ExplosionType.HiOctane, ExplosionType.Car, ExplosionType.Plane,
            ExplosionType.PetrolPump, ExplosionType.Bike, ExplosionType.Boat, ExplosionType.ShipDestroy,
            ExplosionType.Truck, ExplosionType.GasCanister2, ExplosionType.ProgramAR, ExplosionType.Train,
            ExplosionType.Barrel, ExplosionType.Propane, ExplosionType.Blimp, ExplosionType.Tanker,
            ExplosionType.PlaneRocket, ExplosionType.GasTank, ExplosionType.ProxMine, ExplosionType.PipeBomb,
        };

        private readonly List<(Vector3 At, int When)> _seen = new List<(Vector3, int)>();
        private Vector3 _pending;
        private int _pendingAt, _nextPoll;
        private bool _has;

        public void Update(Ped player)
        {
            int now = Game.GameTime;
            if (now < _nextPoll) return;
            _nextPoll = now + PursuitSettings.BlastPollMs;
            _seen.RemoveAll(s => now - s.When >= PursuitSettings.BlastRepeatMs);
            var p = player.Position;
            float half = PursuitSettings.BlastWatch;
            // Una sola consulta mientras no estalle nada.
            if (!Any(-1, p.X - half, p.Y - half, p.Z - half, p.X + half, p.Y + half, p.Z + half)) return;
            foreach (var type in Noisy)
            {
                if (!BlastFinder.Locate((x0, y0, z0, x1, y1, z1) => Any((int)type, x0, y0, z0, x1, y1, z1),
                        p.X, p.Y, p.Z, half, out float x, out float y, out float z)) continue;
                var at = new Vector3(x, y, z);
                // La misma sigue ardiendo: no cuenta otra vez ni se renueva.
                if (_seen.Exists(s => s.At.DistanceTo(at) < PursuitSettings.BlastSame)) return;
                _seen.Add((at, now));
                _pending = at;
                _pendingAt = now;
                _has = true;
                return;
            }
        }

        /// <summary>La última explosión nueva; se entrega una sola vez.</summary>
        public bool TryTake(out Vector3 at, out int when)
        {
            at = _pending;
            when = _pendingAt;
            bool fresh = _has && Game.GameTime - _pendingAt <= PursuitSettings.BlastStaleMs;
            _has = false;
            return fresh;
        }

        private static bool Any(int type, float x0, float y0, float z0, float x1, float y1, float z1) =>
            Function.Call<bool>(Hash.IS_EXPLOSION_IN_AREA, type, x0, y0, z0, x1, y1, z1);
    }
}
