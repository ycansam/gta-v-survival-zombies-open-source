using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events
{
    /// <summary>Los tres criadores de un nido a la vista: los crea, detecta sus muertes y los retira al alejarse.</summary>
    internal sealed class NestBreeders
    {
        private sealed class Slot
        {
            public Ped Ped;
            public int Attempts, NextTry;
            public readonly BreederMark Mark = new BreederMark();
        }

        private readonly Vector3 _nest;
        private readonly int _site;
        private readonly BreederLedger _ledger;
        private readonly BreederFactory _factory;
        private readonly Slot[] _slots = Enumerable.Range(0, BreederSettings.Count).Select(_ => new Slot()).ToArray();

        public NestBreeders(Vector3 nest, int site, BreederLedger ledger, BreederFactory factory)
        {
            _nest = nest;
            _site = site;
            _ledger = ledger;
            _factory = factory;
        }

        public int Killed => Enumerable.Range(0, _slots.Length).Count(i => _ledger.IsDead(_site, i));
        /// <summary>Los que hay que abatir: los tres, menos los que no ha habido forma de crear.</summary>
        public int Required => Enumerable.Range(0, _slots.Length).Count(i => _ledger.IsDead(_site, i) || !Impossible(_slots[i]));
        /// <summary>Los que aún sostienen la cría.</summary>
        public int Remaining => Required - Killed;

        /// <returns>Cuántos han muerto en este fotograma.</returns>
        public int Update(Ped player)
        {
            int fallen = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                if (_ledger.IsDead(_site, i)) continue;
                if (slot.Ped == null || !slot.Ped.Exists()) Spawn(slot, player);
                else if (slot.Ped.IsDead)
                {
                    _ledger.Kill(_site, i);
                    slot.Mark.Remove();
                    slot.Ped = null;
                    fallen++;
                }
                else if (Strayed(slot.Ped)) Discard(slot);
                else slot.Mark.Draw(slot.Ped, player);
            }
            return fallen;
        }

        public void Remove()
        {
            foreach (var slot in _slots) Discard(slot);
        }

        private static bool Impossible(Slot slot) => slot.Ped == null && slot.Attempts >= BreederSettings.MaxAttempts;

        private bool Strayed(Ped ped) => !ped.IsOnScreen
            && (ped.Position.DistanceTo2D(_nest) > BreederSettings.Lost || ped.Position.Z < _nest.Z - BreederSettings.Sunk);

        private void Discard(Slot slot)
        {
            slot.Mark.Remove();
            if (slot.Ped != null) _factory.Remove(slot.Ped);
            slot.Ped = null;
        }

        private void Spawn(Slot slot, Ped player)
        {
            slot.Mark.Remove();
            slot.Ped = null;
            if (Impossible(slot) || Game.GameTime < slot.NextTry || !Pools.PedRoom
                || player.Position.DistanceTo(_nest) > BreederSettings.SpawnRange) return;
            slot.NextTry = Game.GameTime + BreederSettings.RetryMs;
            var near = Spawning.Spawn.Around(_nest, BreederSettings.SpawnMin, BreederSettings.SpawnMax);
            if (!Spawning.Spawn.Ground(near, out var point) || System.Math.Abs(point.Z - _nest.Z) > 3f) point = _nest;
            // Encima del jugador no: no cuenta como fallo.
            if (point.DistanceTo(player.Position) < BreederSettings.SpawnClear) return;
            slot.Ped = _factory.Create(_nest, point, slot.Attempts >= BreederSettings.PlainAfter);
            slot.Attempts = slot.Ped == null ? slot.Attempts + 1 : 0;
        }
    }
}
