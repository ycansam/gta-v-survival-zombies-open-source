using System;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Interiors.Registry
{
    /// <summary>Estado del interior actual del jugador; solo cambia tras dos lecturas iguales con el interior listo.</summary>
    internal sealed class InteriorWatch
    {
        private readonly InteriorProbe _probe;
        private readonly MloRegistry _registry;
        private readonly DiscoveredFile _discovered;
        private uint _pendingHash;
        private int _pendingHandle;

        public int Handle { get; private set; }
        public uint Hash { get; private set; }
        public Vector3 Position { get; private set; }
        public int Room { get; private set; }
        public string Name { get; private set; } = "";
        public string Type { get; private set; } = "";
        public string Rule { get; private set; } = "";
        public bool Inside => Handle != 0;

        /// <summary>Se dispara al cambiar de interior (incluido salir: Handle 0).</summary>
        public event Action<InteriorWatch> Changed;

        public InteriorWatch(InteriorProbe probe, MloRegistry registry, DiscoveredFile discovered)
        {
            _probe = probe;
            _registry = registry;
            _discovered = discovered;
        }

        public void Update(Ped ped)
        {
            if (ped == null || !ped.Exists()) return;
            InteriorReading r = _probe.Read(ped);
            if (r.Handle != 0 && !r.Ready) return;
            Room = r.Room;
            if (r.Handle == Handle && r.Hash == Hash) { _pendingHandle = Handle; _pendingHash = Hash; return; }
            if (r.Handle != _pendingHandle || r.Hash != _pendingHash)
            {
                _pendingHandle = r.Handle;
                _pendingHash = r.Hash;
                return;
            }
            Apply(r);
        }

        private void Apply(InteriorReading r)
        {
            Handle = r.Handle;
            Hash = r.Hash;
            Position = r.Position;
            if (Handle == 0) { Name = Type = Rule = ""; }
            else if (_registry.TryGet(Hash, out MloInfo info)) { Name = info.Name; Type = info.Type; Rule = info.Rule; }
            else
            {
                Name = "desconocido " + Hash; Type = "otro"; Rule = "";
                _discovered.Add(Hash, Position);
            }
            Changed?.Invoke(this);
        }

        public string Summary => Handle == 0 ? "[interior] fuera"
            : $"[interior] #{Handle} {Name} · {Type} · regla {Rule} · hab {Room} · {Position.X:0},{Position.Y:0},{Position.Z:0}";
    }
}
