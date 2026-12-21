using System;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Events
{
    /// <summary>Los elementos secundarios del nido: se rompen a golpes, tiros, explosiones o fuego. Con suficientes rotos, el nido queda a la vista.</summary>
    internal sealed class NestEggs
    {
        private readonly NestBuilder _builder;
        private readonly int _total;
        private Vector3 _lastImpact;
        private int _nextFireCheck;

        public NestEggs(NestBuilder builder, int total, int brokenMask)
        {
            _builder = builder;
            _total = total;
            Mask = brokenMask;
        }

        /// <summary>Un bit por huevo roto: es lo que se guarda.</summary>
        public int Mask { get; private set; }

        public int Broken
        {
            get { int n = 0; for (int m = Mask; m != 0; m >>= 1) n += m & 1; return n; }
        }

        /// <summary>Los que hay que romper: tres, o menos si algunos no llegaron a crearse.</summary>
        public int Needed
        {
            get
            {
                if (!_builder.Done) return Math.Min(NestSettings.EggsRequired, _total);
                int alive = _builder.Pieces.Count(p => p.Egg >= 0 && p.Prop.Exists());
                return Math.Min(NestSettings.EggsRequired, Broken + alive);
            }
        }

        public bool Open => Broken >= Needed;

        /// <returns>Cuántos se han roto en este fotograma.</returns>
        public int Hit(Ped player, Vector3 impact, bool blow)
        {
            bool fresh = impact != Vector3.Zero && impact != _lastImpact;
            if (impact != Vector3.Zero) _lastImpact = impact;
            bool fireCheck = Game.GameTime >= _nextFireCheck;
            if (fireCheck) _nextFireCheck = Game.GameTime + 400;
            var eggs = _builder.Pieces.Where(p => p.Egg >= 0 && p.Prop.Exists()).ToList();
            var struck = blow
                ? eggs.Where(e => e.At.DistanceTo(player.Position) < NestSettings.BlowReach).OrderBy(e => e.At.DistanceTo(player.Position)).FirstOrDefault()
                : null;
            int broken = 0;
            foreach (var egg in eggs)
            {
                int damage = 0;
                if (fresh && impact.DistanceTo(egg.At) < NestSettings.EggHitRadius) damage = NestSettings.BulletDamage;
                else if (egg == struck) damage = NestSettings.BlowDamage;
                else if (Function.Call<bool>(Hash.IS_EXPLOSION_IN_SPHERE, -1, egg.At.X, egg.At.Y, egg.At.Z, NestSettings.ExplosionReach)) damage = NestSettings.EggHealth;
                else if (fireCheck && Function.Call<int>(Hash.GET_NUMBER_OF_FIRES_IN_RANGE, egg.At.X, egg.At.Y, egg.At.Z, NestSettings.FireReach) > 0) damage = NestSettings.EggHealth;
                if (damage == 0) continue;
                egg.Health -= damage;
                if (egg.Health > 0) continue;
                Mask |= 1 << egg.Egg;
                NestFx.Burst(NestFx.BurstEffect, egg.At + new Vector3(0f, 0f, 0.3f), 1.4f);
                egg.Prop.Delete();
                broken++;
            }
            return broken;
        }
    }
}
