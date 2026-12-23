using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Ciudad viva: pone cuerpo a los apuntes del censo que quedan cerca (o por delante al conducir) y
    /// repuebla poco a poco las zonas diezmadas. Quien queda atrás vuelve al censo desde la horda.
    /// </summary>
    internal sealed class Population
    {
        /// <summary>Hasta dónde se da cuerpo a los apuntes del censo (el minimapa no enseña durmientes más lejos).</summary>
        internal const float LoadRadius = 220f;
        private const float AheadRadius = 120f, SeedRadius = 300f, RegrowFrom = 80f;
        private const float FastMin = 140f, NotOnPlayer = 12f;
        private const int PerStep = 4, FastPerStep = 8, LoadingPerStep = 15, Tries = 16, LoadingTries = 60, Freed = 2;
        private const int RetryMs = 3000, PlanMs = 500, BudgetMs = 3, LoadingBudgetMs = 12, RegrowMs = 20000, SaveMs = 120000;

        private readonly Census _census;
        private readonly Horde _horde;
        private readonly Bodies _bodies;
        private readonly CensusFile _file;
        private readonly Ramp _ramp = new Ramp();
        private bool _topUp;
        private int _seed, _nextSave, _nextPlan, _at;
        private readonly List<((int X, int Y) Home, Sleeper Sleeper, float Distance)> _queue =
            new List<((int, int), Sleeper, float)>();
        private readonly System.Diagnostics.Stopwatch _spent = new System.Diagnostics.Stopwatch();

        public Population(Census census, Horde horde, Bodies bodies, CensusFile file)
        {
            _census = census;
            _horde = horde;
            _bodies = bodies;
            _file = file;
        }

        /// <summary>Los que se quieren ya puestos al acabar la carga.</summary>
        public int LoadTarget => _ramp.Target(true);

        /// <summary>Terminada la carga, el tope va subiendo desde aquí.</summary>
        public void Loaded() => _ramp.Reset();

        public void Load(int seed)
        {
            _topUp = true;
            _seed = seed;
            _file.Load(_census, seed);
            _nextSave = Game.GameTime + SaveMs;
        }

        public void Save()
        {
            if (_seed == 0) return;
            _file.Save(_census, _seed, _horde.Members.Where(m => !m.IsGone && !m.Kind.IsBreeder && !m.Nested).Select(Census.Snapshot));
        }

        /// <summary>Borra el censo en disco: la siguiente carga reparte de nuevo con la semilla.</summary>
        public void Forget() => _file.Delete();

        public void Update(Ped player, Vector3? refuge, bool loading)
        {
            // Cada medio segundo se decide a quién toca; los cuerpos se crean de pocos en pocos.
            if (Game.GameTime >= _nextPlan)
            {
                _nextPlan = Game.GameTime + PlanMs;
                var focus = Outlook.Focus(player);
                Discover(player.Position, focus);
                Plan(player.Position, focus);
            }
            Embody(player, refuge, loading);
            if (Game.GameTime < _nextSave) return;
            _nextSave = Game.GameTime + SaveMs;
            Save();
        }

        private static IEnumerable<(int X, int Y)> Around(Vector3 center, float radius)
        {
            var (cx, cy) = Census.Of(center);
            int reach = (int)Math.Ceiling(radius / Census.Size);
            for (int x = cx - reach; x <= cx + reach; x++)
                for (int y = cy - reach; y <= cy + reach; y++)
                    if (Census.Middle((x, y), center.Z).DistanceTo2D(center) <= radius) yield return (x, y);
        }

        // Zonas nuevas se pueblan de golpe; las diezmadas, de uno en uno y sin que se vea.
        private void Discover(Vector3 player, Vector3 focus)
        {
            foreach (var id in Around(player, SeedRadius).Concat(Around(focus, SeedRadius)).Distinct())
            {
                if (!_census.TryGet(id, out var block))
                {
                    block = _census.Open(id);
                    block.NextRegrow = Game.GameTime + RegrowMs;
                    Census.Clump(block, id, Census.Capacity(id), player.Z);
                }
                // Al entrar, las zonas ya conocidas se rellenan de golpe: no queda hueco.
                else if (_topUp)
                {
                    int missing = Census.Capacity(id) - block.Waiting.Count - block.Alive;
                    if (missing > 0) Census.Clump(block, id, missing, player.Z);
                }
                else if (Game.GameTime >= block.NextRegrow && block.Waiting.Count + block.Alive < Census.Capacity(id)
                    && Census.Middle(id, player.Z).DistanceTo2D(player) > RegrowFrom)
                {
                    block.NextRegrow = Game.GameTime + RegrowMs;
                    Census.Clump(block, id, 1, player.Z);
                }
            }
            _topUp = false;
        }

        private void Plan(Vector3 at, Vector3 focus)
        {
            _queue.Clear();
            _at = 0;
            foreach (var id in Around(at, LoadRadius).Concat(Around(focus, AheadRadius)).Distinct())
            {
                if (!_census.TryGet(id, out var block)) continue;
                foreach (var sleeper in block.Waiting)
                    if (Game.GameTime >= sleeper.NotBefore)
                        _queue.Add((id, sleeper, Math.Min(sleeper.At.DistanceTo2D(at), sleeper.At.DistanceTo2D(focus))));
            }
            var forward = GameplayCamera.Direction;
            _queue.Sort((a, b) => Rings.Score(a.Sleeper.At, at, forward).CompareTo(Rings.Score(b.Sleeper.At, at, forward)));
        }

        private void Embody(Ped player, Vector3? refuge, bool loading)
        {
            if (_at >= _queue.Count) return;
            // Sin sitio, los de atrás ceden el suyo a los que están más cerca.
            int target = _ramp.Target(loading);
            if (!Pools.HordeRoom || _horde.Count >= target) _horde.StowFarthest(player, _queue[_at].Distance + 60f, Freed);
            bool fast = !loading && Outlook.Fast(player);
            float closest = fast ? FastMin : loading ? NotOnPlayer : InfectedSettings.SpawnMin;
            int limit = loading ? LoadingPerStep : fast ? FastPerStep : PerStep;
            int made = 0, tried = 0;
            var rings = Rings.Count(_horde.Members, player.Position);
            _spent.Restart();
            while (_at < _queue.Count && made < limit && tried < (loading ? LoadingTries : Tries) && Pools.HordeRoom
                && _horde.Count < target && _spent.ElapsedMilliseconds < (loading ? LoadingBudgetMs : BudgetMs))
            {
                var (home, sleeper, distance) = _queue[_at++];
                if (Rings.Full(rings, distance)) continue;
                tried++;
                if (!_bodies.TryFind(sleeper, player, refuge, loading, closest))
                {
                    sleeper.NotBefore = Game.GameTime + RetryMs;
                    continue;
                }
                var ped = _bodies.Make(sleeper);
                if (ped == null || !_census.TryGet(home, out var block)) continue;
                block.Waiting.Remove(sleeper);
                _horde.Add(ped, sleeper.Kind < 0 ? null : Census.Kinds[sleeper.Kind], sleeper.Dormant);
                _census.Embodied(ped, home);
                Pools.AddPed();
                Rings.Add(rings, distance);
                made++;
            }
        }
    }
}
