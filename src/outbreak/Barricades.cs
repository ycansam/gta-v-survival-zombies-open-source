using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Scenario
{
    /// <summary>Cortes de calle con restos junto a puntos calientes y campamentos.</summary>
    internal sealed class Barricades
    {
        private static readonly Vector3[] Sites = WorldSettings.Hotspots.Concat(WorldSettings.Roadblocks)
            .Concat(OutpostSettings.All.Select(o => o.Position)).ToArray();

        private readonly Dictionary<int, List<Prop>> _built = new Dictionary<int, List<Prop>>();
        private readonly MilitaryVehicles _vehicles = new MilitaryVehicles();
        private readonly Layout _layout;

        private readonly Corridors _corridors;
        private readonly HashSet<string> _laned = new HashSet<string>();

        public Barricades(Layout layout, Corridors corridors)
        {
            _layout = layout;
            _corridors = corridors;
        }

        // El carril libre de cada corte, también sobre lo que ya estaba apuntado.
        private void Lane(int site, int k, Vector3 road, float heading, float back, float ahead)
        {
            string id = $"road{site}:{k}";
            if (!_laned.Add(id)) return;
            var along = Roads.Along(heading);
            _corridors.Add(new Corridor(id, new[] { road - along * back, road + along * ahead }));
            _layout.Carve("road" + site, new Corridor(id, new[] { road - along * back, road + along * ahead }));
        }

        private void Lanes(int site)
        {
            var checkpoint = OutpostSettings.All.FirstOrDefault(o => o.Checkpoint && o.Position == Sites[site]);
            if (checkpoint != null)
            {
                if (Spawn.Road(checkpoint.Position, out var gate, out float facing)) Lane(site, 0, gate, facing, 28f, 14f);
                return;
            }
            int k = 0;
            foreach (float offset in new[] { -35f, 35f })
            {
                var near = Sites[site] + new Vector3(offset, offset * 0.5f, 0f);
                if (Spawn.Road(near, out var road, out float heading)) Lane(site, k, road, heading, 12f, 16f);
                k++;
            }
        }

        public bool IsMilitary(Vehicle vehicle) => _vehicles.Owns(vehicle);

        /// <summary>Antes de guardar: la flota que ya recuerda el mundo no vuelve a salir en su plaza.</summary>
        public void Reconcile(Ped player) => _vehicles.Reconcile(player);

        public int PendingVehicles(Vector3 around) => _vehicles.Pending(around);

        public void Update(Ped player, bool loading)
        {
            _vehicles.Update(player, loading);
            for (int i = 0; i < Sites.Length; i++)
            {
                bool near = Sites[i].DistanceTo(player.Position) < WorldSettings.SceneLoadRadius;
                if (near) Lanes(i);
                if (near && !_built.ContainsKey(i)) Build(i);
                else if (!near && _built.ContainsKey(i)) Demolish(i);
                if (_built.TryGetValue(i, out var props) && _layout.Settle("road" + i, Sites[i], props.ToList<Entity>())) props.Clear();
            }
        }

        public void Clear()
        {
            foreach (int key in _built.Keys.ToList()) Demolish(key);
        }

        private void Build(int site)
        {
            var props = new List<Prop>();
            // Lo apuntado lo pone el almacén; aquí solo queda la flota.
            bool stored = _layout.Has("road" + site);
            var checkpoint = OutpostSettings.All.FirstOrDefault(o => o.Checkpoint && o.Position == Sites[site]);
            if (checkpoint != null)
            {
                Checkpoint(props, checkpoint, site, stored);
                if (props.Count > 0 || stored) _built[site] = props;
                return;
            }
            // Dos cortes de calle a cierta distancia: restos de vehículos y hormigón.
            foreach (float offset in stored ? new float[0] : new[] { -35f, 35f })
            {
                var near = Sites[site] + new Vector3(offset, offset * 0.5f, 0f);
                if (!Spawn.Road(near, out var road, out float heading)
                    || CampZones.Blocked(road, CampZones.Clear + 11f)) continue;
                var across = Roads.Across(heading);
                var along = Roads.Along(heading);
                WallBuilder.Line(props, road - across * 8f, road + across * 3f, WallStyle.Wrecks, site);
                WallBuilder.Line(props, road + across * 3f + along * 4f, road + across * 9f + along * 4f, WallStyle.Concrete, site);
                WallBuilder.Place(props, "prop_worklight_03b", road + across * 9f, heading);
            }
            _corridors.Cut(props);
            var outpost = OutpostSettings.All.FirstOrDefault(o => o.Position == Sites[site]);
            if (outpost != null && outpost.Military)
            {
                _vehicles.Park(site, outpost, outpost.Position);
                _built[site] = props;
                return;
            }
            // Sin nodos de calle cargados se reintenta en la siguiente pasada.
            if (props.Count > 0 || stored) _built[site] = props;
        }

        // Muro a ambos lados de la calzada con un paso central (la barrera la pone Gates).
        private void Checkpoint(List<Prop> props, Outpost outpost, int site, bool stored)
        {
            if (!Spawn.Road(outpost.Position, out var road, out float heading)) return;
            var across = Roads.Across(heading);
            var along = Roads.Along(heading);
            foreach (float sign in stored ? new float[0] : new[] { -1f, 1f })
            {
                var edge = across * sign;
                // Hormigón delante, contenedores en los extremos y sacos en segunda línea.
                WallBuilder.Line(props, road + edge * 6f, road + edge * 14f, WallStyle.Concrete, site);
                WallBuilder.Line(props, road + edge * 14f, road + edge * 27f, WallStyle.Containers, site);
                WallBuilder.Line(props, road + edge * 7f + along * 6f, road + edge * 15f + along * 6f, WallStyle.Hesco, site);
                WallBuilder.Place(props, "prop_worklight_03b", road + edge * 7f - along * 4f, heading + 90f - 90f * sign);
                WallBuilder.Place(props, "prop_barrel_02a", road + edge * 5f - along * 2f, heading);
            }
            if (!stored)
            {
                WallBuilder.Place(props, "prop_barier_conc_05c", road - along * 12f + across * 2.5f, heading);
                WallBuilder.Place(props, "prop_barier_conc_05c", road - along * 20f - across * 2.5f, heading);
            }
            _corridors.Cut(props);
            _vehicles.Park(site, outpost, road + across * 14f - along * 14f);
        }

        private void Demolish(int site)
        {
            foreach (var prop in _built[site].Where(p => p.Exists())) prop.Delete();
            _built.Remove(site);
            _vehicles.Remove(site);
        }
    }
}
