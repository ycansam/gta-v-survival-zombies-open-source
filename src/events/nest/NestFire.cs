using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events
{
    /// <summary>El nido ardiendo unos segundos: llamas de gasolina y pequeñas explosiones de fuego a su alrededor.</summary>
    internal sealed class NestFire
    {
        private readonly Vector3 _center;
        private readonly List<int> _fires = new List<int>();
        private readonly int _until;
        private int _next;

        public NestFire(Vector3 center)
        {
            _center = center;
            _until = Game.GameTime + NestSettings.BurnMs;
            for (int i = 0; i < 3; i++)
            {
                var at = Spawn.Around(center, 1.5f, NestSettings.FireMax);
                int fire = Function.Call<int>(Hash.START_SCRIPT_FIRE, at.X, at.Y, center.Z, 4, true);
                if (fire != 0) _fires.Add(fire);
            }
            NestFx.Burst(NestFx.SmokeEffect, center, 1.5f);
        }

        /// <returns>Falso cuando ya se ha apagado.</returns>
        public bool Update()
        {
            if (Game.GameTime >= _until)
            {
                Stop();
                return false;
            }
            if (Game.GameTime < _next) return true;
            _next = Game.GameTime + NestSettings.FireEveryMs;
            var at = Spawn.Around(_center, NestSettings.FireMin, NestSettings.FireMax);
            Function.Call(Hash.ADD_EXPLOSION, at.X, at.Y, _center.Z, 3, 0.3f, true, false, 0.15f, true);
            return true;
        }

        public void Stop()
        {
            foreach (int fire in _fires) Function.Call(Hash.REMOVE_SCRIPT_FIRE, fire);
            _fires.Clear();
        }
    }
}
