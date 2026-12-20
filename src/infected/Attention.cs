using System.Collections.Generic;
using System.Linq;
using GTA;

namespace UltimoRefugio.Infected
{
    /// <summary>Quién está llamando la atención a tiros y cuántos van ya a por cada presa.</summary>
    internal sealed class Attention
    {
        /// <summary>A quien dispara se le localiza por el ruido y el fogonazo, sin necesidad de verlo.</summary>
        public const float ShotReach = 70f;
        private const int ShotMs = 5000;
        // Cada cuatro encima, la presa "queda" el doble de lejos; la actual se abandona de mala gana.
        private const float Crowd = 4f, Loyalty = 0.8f;

        private readonly Dictionary<int, int> _shots = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _hunters = new Dictionary<int, int>();

        public void Count(IEnumerable<InfectedPed> horde)
        {
            _hunters.Clear();
            foreach (var target in horde.Select(m => m.Target).Where(t => t != null)) Add(target, 1);
        }

        public void Listen(Ped player, IEnumerable<Ped> survivors)
        {
            foreach (var ped in survivors.Concat(new[] { player }))
                if (ped.Exists() && ped.IsShooting) Fired(ped);
        }

        public void Fired(Ped ped) => _shots[ped.Handle] = Game.GameTime + ShotMs;

        public bool Shooting(Ped ped) => _shots.TryGetValue(ped.Handle, out int until) && Game.GameTime < until;

        public void Switch(Ped from, Ped to)
        {
            if (from != null) Add(from, -1);
            if (to != null) Add(to, 1);
        }

        /// <summary>Lo poco que apetece una presa: su distancia, inflada por los que ya la acosan.</summary>
        public float Cost(Ped candidate, Ped current, float distance)
        {
            _hunters.TryGetValue(candidate.Handle, out int others);
            bool mine = current != null && current.Handle == candidate.Handle;
            if (mine) others--;
            return distance * (1f + System.Math.Max(0, others) / Crowd) * (mine ? Loyalty : 1f);
        }

        private void Add(Ped target, int step)
        {
            _hunters.TryGetValue(target.Handle, out int count);
            _hunters[target.Handle] = count + step;
        }
    }
}
