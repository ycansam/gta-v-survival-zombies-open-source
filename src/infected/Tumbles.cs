using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>El caos de la carrera: tropiezan y arrollan a la gente.</summary>
    internal sealed class Tumbles
    {
        private const int EveryMs = 300, VictimMs = 6000;
        private const float Running = 2.5f, Nearby = 70f, Shove = 1.2f;

        private readonly Dictionary<int, int> _spared = new Dictionary<int, int>();
        private int _nextAt, _tripAt;

        public void Update(IEnumerable<InfectedPed> horde, IReadOnlyList<Ped> people)
        {
            if (Game.GameTime < _nextAt) return;
            _nextAt = Game.GameTime + EveryMs;
            var player = Game.Player.Character;
            var active = horde.Where(m => !m.IsGone && !m.Ped.IsRagdoll && !m.Ped.IsGettingUp
                && m.Ped.Position.DistanceTo(player.Position) < Nearby).ToList();
            var runners = active.Where(m => m.Target != null && m.Ped.Speed > Running).ToList();
            Trample(runners, people, player);
            Trip(runners.Where(m => !m.Kind.IsBreeder).ToList(), player);
        }

        // El que corre se lleva por delante a quien pille, menos al jugador.
        private void Trample(List<InfectedPed> runners, IReadOnlyList<Ped> people, Ped player)
        {
            if (people == null) return;
            foreach (var person in people)
            {
                if (!person.Exists() || person.IsDead || person == player || person.IsRagdoll || person.IsInVehicle()) continue;
                if (_spared.TryGetValue(person.Handle, out int until) && Game.GameTime < until) continue;
                var runner = runners.FirstOrDefault(m => m.Ped.Position.DistanceTo(person.Position) < Shove);
                if (runner == null || Spawn.Next(0, 100) >= 45) continue;
                _spared[person.Handle] = Game.GameTime + VictimMs;
                var push = person.Position - runner.Ped.Position;
                push.Z = 0f;
                push.Normalize();
                Fall(person, 1200);
                person.Velocity = push * 4f + new Vector3(0f, 0f, 1.5f);
            }
        }

        // De tanto en tanto uno se va al suelo en plena carrera.
        private void Trip(List<InfectedPed> runners, Ped player)
        {
            if (Game.GameTime < _tripAt || runners.Count == 0) return;
            _tripAt = Game.GameTime + Spawn.Next(12000, 30000);
            var member = runners[Spawn.Next(0, runners.Count)];
            // Pegado al jugador no: el golpe que ya se veía venir se perdería.
            if (member.Ped.Position.DistanceTo(player.Position) < 4f) return;
            var going = member.Ped.Velocity;
            Fall(member.Ped, 1000);
            member.Ped.Velocity = going;
            member.Reorder();
        }

        private static void Fall(Ped ped, int ms) =>
            Function.Call(Hash.SET_PED_TO_RAGDOLL, ped, ms, ms + 800, 0, false, false, false);
    }
}
