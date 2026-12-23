using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Events.Bandits;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events
{
    /// <summary>Un grupo que anda suelto por el mundo, con su vehículo si lo tiene.</summary>
    internal sealed class Encounter
    {
        private const float Forget = 380f, ChaseEnds = 30f;
        private readonly Blip _blip;
        public bool OnFoot { get; set; }
        public string Name { get; }
        public BlipColor Colour { get; }
        private readonly Queue<System.Func<Ped>> _pending = new Queue<System.Func<Ped>>();
        private int _nextFill;

        public Encounter(bool hostile, List<Ped> crew, Vehicle vehicle, BlipColor colour, string name)
        {
            Name = name;
            Colour = colour;
            Hostile = hostile;
            Crew = crew;
            Vehicle = vehicle;
            if (vehicle != null) Vehicles.Add(vehicle);
            _blip = (vehicle != null ? (Entity)vehicle : crew[0]).AddBlip();
            _blip.Color = hostile ? BanditSettings.MarkColor : colour;
            _blip.Name = name;
        }

        public bool Hostile { get; private set; }
        public BanditBrain Brain { get; set; }
        public bool Fleeing => Brain != null && Brain.Fleeing;
        public List<Ped> Crew { get; }
        public Vehicle Vehicle { get; }
        /// <summary>Todos los vehículos del grupo (el primero es Vehicle).</summary>
        public List<Vehicle> Vehicles { get; } = new List<Vehicle>();
        /// <summary>Si el grupo patrulla (y no va directo a por el jugador) mientras no detecta a nadie.</summary>
        public bool Patrol { get; set; }
        public int Rarity { get; set; }
        public IEnumerable<Ped> Alive => Crew.Where(p => p.Exists() && !p.IsDead);

        public bool IsOver(Ped player) =>
            !Alive.Any() || Alive.All(p => p.Position.DistanceTo(player.Position) > Forget);

        /// <summary>Los bandidos en coche se bajan a disparar cuando te alcanzan.</summary>
        public void Update(Ped player)
        {
            Fill();
            // Sin vehículo el punto va sobre el primero del grupo: no se queda en su cadáver.
            if (Vehicle == null && _blip.Exists() && Crew[0].Exists() && Crew[0].IsDead) _blip.Delete();
            if (!Hostile || OnFoot || Vehicles.Count == 0 || Fleeing) return;
            if (!Alive.Any(p => p.Position.DistanceTo(player.Position) < ChaseEnds)) return;
            OnFoot = true;
            foreach (var ped in Alive) ped.Task.FightAgainst(player);
        }

        /// <summary>Bandidos que faltan por aparecer: uno cada pocos cientos de ms, y nunca por encima del tope de personajes.</summary>
        public void Enqueue(System.Func<Ped> create) => _pending.Enqueue(create);

        public void Flush()
        {
            while (_pending.Count > 0) AddNext();
        }

        private void Fill()
        {
            if (_pending.Count == 0 || Game.GameTime < _nextFill) return;
            _nextFill = Game.GameTime + BanditSettings.SpawnStepMs;
            if (!Pools.PedRoom) { _pending.Clear(); return; }
            AddNext();
        }

        private void AddNext()
        {
            var ped = _pending.Dequeue()();
            if (ped == null) return;
            Crew.Add(ped);
            Pools.AddPed();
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
            entities.AddRange(Vehicles.Cast<Entity>());
            foreach (var entity in entities.Where(e => e.Exists()))
            {
                if (delete && (current == null || entity.Handle != current.Handle)) entity.Delete();
                else if (!delete && entity is Ped ped) Leftovers.Keep(ped);
                else Leftovers.Disown(entity);
            }
        }
    }
}
