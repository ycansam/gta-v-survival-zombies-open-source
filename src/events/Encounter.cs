using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Events
{
    /// <summary>Un grupo que anda suelto por el mundo, con su vehículo si lo tiene.</summary>
    internal sealed class Encounter
    {
        private const float Forget = 380f, ChaseEnds = 30f;
        private readonly Blip _blip;
        private bool _onFoot;

        public Encounter(bool hostile, List<Ped> crew, Vehicle vehicle, BlipColor colour, string name)
        {
            Hostile = hostile;
            Crew = crew;
            Vehicle = vehicle;
            _blip = (vehicle != null ? (Entity)vehicle : crew[0]).AddBlip();
            _blip.Color = colour;
            _blip.Name = name;
        }

        public bool Hostile { get; private set; }
        public List<Ped> Crew { get; }
        public Vehicle Vehicle { get; }
        public IEnumerable<Ped> Alive => Crew.Where(p => p.Exists() && !p.IsDead);

        public bool IsOver(Ped player) =>
            !Alive.Any() || Alive.All(p => p.Position.DistanceTo(player.Position) > Forget);

        /// <summary>Los bandidos en coche se bajan a disparar cuando te alcanzan.</summary>
        public void Update(Ped player)
        {
            if (!Hostile || _onFoot || Vehicle == null) return;
            if (!Alive.Any(p => p.Position.DistanceTo(player.Position) < ChaseEnds)) return;
            _onFoot = true;
            foreach (var ped in Alive) ped.Task.FightAgainst(player);
        }

        public void Turn(RelationshipGroup group, Ped player)
        {
            Hostile = true;
            foreach (var ped in Alive)
            {
                ped.RelationshipGroup = group;
                ped.Task.FightAgainst(player);
            }
        }

        /// <param name="delete">Falso deja los cuerpos en el mundo para poder registrarlos.</param>
        public void End(bool delete)
        {
            if (_blip.Exists()) _blip.Delete();
            var current = Game.Player.Character.CurrentVehicle;
            var entities = Crew.Cast<Entity>().ToList();
            if (Vehicle != null) entities.Add(Vehicle);
            foreach (var entity in entities.Where(e => e.Exists()))
            {
                if (delete && (current == null || entity.Handle != current.Handle)) entity.Delete();
                else entity.MarkAsNoLongerNeeded();
            }
        }
    }
}
