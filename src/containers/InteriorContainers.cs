using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Interiors.Loot;
using UltimoRefugio.Items;
using UltimoRefugio.Search;
using UltimoRefugio.Vehicles;

namespace UltimoRefugio.Containers
{
    /// <summary>Muebles registrables del interior actual: cuál está a mano, su aviso y su registro.</summary>
    internal sealed class InteriorContainers
    {
        private const float Reach = 1.6f, Height = 1.8f;

        private sealed class Spot
        {
            public ContainerKind Kind;
            public Vector3 At;
            public string Key;
            public LootPlace Place;
        }

        private readonly ContainerStore _store;
        private readonly List<Spot> _spots = new List<Spot>();
        private InteriorVisit _visit;
        /// <summary>Gasta una llave de caja fuerte; falso si no hay.</summary>
        public Func<bool> UseSafeKey;

        public InteriorContainers(ContainerStore store) => _store = store;

        public void Enter(InteriorVisit visit)
        {
            Leave();
            _visit = visit;
            if (visit.Shape == null) return;
            foreach (var pick in ContainerPicker.Pick(visit.Shape.Spots.Select(s => (s.Name, s.Local.X, s.Local.Y, s.Local.Z)).ToList()))
            {
                var spot = visit.Shape.Spots[pick.Index];
                var at = Function.Call<Vector3>(Hash.GET_OFFSET_FROM_INTERIOR_IN_WORLD_COORDS, visit.Handle, spot.Local.X, spot.Local.Y, spot.Local.Z);
                _spots.Add(new Spot
                {
                    Kind = pick.Kind, At = at, Key = visit.Key + "#" + pick.Index,
                    Place = RoomPlaces.For(visit.Place, visit.RoomName(spot.Room)),
                });
            }
        }

        public void Leave()
        {
            _spots.Clear();
            _visit = null;
        }

        public (string Text, Vector3 At) Prompt(Ped player)
        {
            var spot = Near(player);
            if (spot == null) return (null, Vector3.Zero);
            string name = ContainerProfile.Of(spot.Kind).Name;
            return (_store.IsEmpty(spot.Key, _visit.Cycle) ? $"{name}: vacío" : $"Pulsa ~INPUT_CONTEXT~ para registrar: {name.ToLowerInvariant()}",
                spot.At + new Vector3(0f, 0f, 0.3f));
        }

        public bool Use(Ped player, StorageMenu menu, SearchSession search)
        {
            var spot = Near(player);
            if (spot == null) return false;
            var visit = _visit;
            if (_store.Visited(spot.Key, visit.Cycle)) { Open(spot, visit, menu); return true; }
            string name = ContainerProfile.Of(spot.Kind).Name;
            search.Begin(player, new SearchRequest
            {
                Title = $"Registrando: {name.ToLowerInvariant()}", At = spot.At,
                Kind = spot.Kind == ContainerKind.Safe && !(UseSafeKey?.Invoke() ?? false) ? SearchKind.Safe : SearchKind.Furniture,
                Valid = () => _visit == visit,
                Done = () => Open(spot, visit, menu),
            });
            return true;
        }

        private void Open(Spot spot, InteriorVisit visit, StorageMenu menu)
        {
            var box = _store.Get(spot.Key, visit.Cycle, spot.Kind, spot.Place, visit.Quality);
            if (box.Weight <= 0f) return; // el propio aviso dice «vacío»
            // Se apunta ya al abrir: un autoguardado con el menú abierto no puede guardar la mochila sin el mueble.
            _store.MarkModified(spot.Key);
            var source = new ContainerSource(ContainerProfile.Of(spot.Kind).Name, spot.At);
            menu.Open(source, box, () => _store.MarkModified(spot.Key));
        }

        private Spot Near(Ped player)
        {
            if (player.IsInVehicle()) return null;
            var at = player.Position;
            return _spots.Where(s => s.At.DistanceTo2D(at) < Reach && Math.Abs(s.At.Z - at.Z) < Height)
                .OrderBy(s => s.At.DistanceTo(at)).FirstOrDefault();
        }
    }
}
