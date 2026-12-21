using GTA;
using UltimoRefugio.Config;
using UltimoRefugio.Infected;

namespace UltimoRefugio.Companion
{
    /// <summary>Elige el infectado al que se lanza el perro (solo lee la horda).</summary>
    internal sealed class DogTargets
    {
        private const float DogReach = 18f, PlayerReach = 25f, NearPlayer = 10f, KeepMargin = 3f;
        private readonly Horde _horde;
        private Ped _current;

        public DogTargets(Horde horde) { _horde = horde; }

        public void Reset() => _current = null;

        /// <summary>El más cercano al jugador entre los que le amenazan o están cerca; conserva el actual mientras valga.</summary>
        public Ped Pick(Ped dog, Ped player)
        {
            if (SafeZones.Contains(player.Position)) return _current = null;
            Ped best = null;
            float bestDistance = float.MaxValue, currentDistance = float.MaxValue;
            foreach (var member in _horde.Members)
            {
                if (member.IsGone) continue;
                var ped = member.Ped;
                float fromPlayer = ped.Position.DistanceTo(player.Position);
                if (fromPlayer > PlayerReach || ped.Position.DistanceTo(dog.Position) > DogReach) continue;
                if (member.Target == null && fromPlayer > NearPlayer) continue;
                if (_current != null && ped.Handle == _current.Handle) currentDistance = fromPlayer;
                if (fromPlayer < bestDistance) { bestDistance = fromPlayer; best = ped; }
            }
            if (currentDistance <= bestDistance + KeepMargin && _current != null) return _current;
            if (best == null && _current != null) Diagnostics.Breadcrumb.Step("perro: objetivo perdido");
            else if (best != null && (_current == null || _current.Handle != best.Handle))
                Diagnostics.Breadcrumb.Step($"perro: objetivo {best.Handle} a {bestDistance:0} m");
            return _current = best;
        }
    }
}
