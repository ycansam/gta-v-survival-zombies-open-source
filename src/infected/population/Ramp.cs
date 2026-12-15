using System;
using GTA;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Cuántos cuerpos puede haber ahora: un grupo al entrar y el resto poco a poco.</summary>
    internal sealed class Ramp
    {
        private const int Start = 140, PerSecond = 15;
        private int _since;

        public void Reset() => _since = Game.GameTime;

        public int Target(bool loading)
        {
            int cap = Pools.HordeCap;
            if (loading) return Math.Min(Start, cap);
            return Math.Min(cap, Start + Math.Max(0, Game.GameTime - _since) / 1000 * PerSecond);
        }
    }
}
