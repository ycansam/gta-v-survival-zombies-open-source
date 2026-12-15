using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Camps
{
    /// <summary>Cercos cerrados con una sola entrada: que está siempre libre.</summary>
    internal sealed class Fortifications
    {
        private const float CampRadius = 17f;
        
        private sealed class Site
        {
            public Enclosure Shape;
            public bool Gated;
            public List<Prop> Walls, Towers, Decor;
            public readonly List<(string Name, Vector3 At, float Heading)> Pending = new List<(string, Vector3, float)>();
        }

        private struct Wanted
        {
            public Vector3 At;
            public float Radius;
            public bool Gated;
        }

        private readonly Layout _layout;
        private readonly Dictionary<(Vector3, float), Site> _built = new Dictionary<(Vector3, float), Site>();

        public Fortifications(Layout layout) => _layout = layout;

        /// <summary>Recintos levantados ahora mismo.</summary>
        public IEnumerable<Enclosure> Enclosures => _built.Values.Select(s => s.Shape);

        /// <summary>Los de campamento: entradas siempre abiertas y con guardia propia.</summary>
        public IEnumerable<Enclosure> Camps => _built.Values.Where(s => !s.Gated).Select(s => s.Shape);

        /// <summary>Lo alto de los contenedores de las bases, donde van los tiradores.</summary>
        public IEnumerable<(Prop Tower, bool Military)> Posts =>
            _built.Values.SelectMany(s => s.Towers.Select(t => (t, s.Gated)));

        public static float BaseRadius(Tier tier) => tier == Tier.Aerodromo ? 45f : tier == Tier.Fortaleza ? 28f : 22f;

        public void Update(Ped player, IEnumerable<Vector3> camps)
        {
            var bases = OutpostSettings.All.Where(o => o.Military && !o.Checkpoint)
                .Select(o => new Wanted { At = o.Position, Radius = BaseRadius(o.Tier), Gated = true })
                .Concat(StrongholdSettings.All.Select(s => new Wanted
                    { At = s.Center, Radius = StrongholdSettings.Radius, Gated = true })).ToList();
            // Un campamento pegado a un recinto grande ya está protegido por él.
            var wanted = bases.Concat(camps.Where(c => bases.All(b => b.At.DistanceTo2D(c) > b.Radius + CampRadius * 0.7f))
                .Select(c => new Wanted { At = c, Radius = CampRadius })).ToList();

            foreach (var key in _built.Keys.ToList())
                if (!wanted.Any(w => (w.At, w.Radius) == key) || key.Item1.DistanceTo(player.Position) > WorldSettings.SceneLoadRadius)
                    Demolish(key);
            foreach (var spot in wanted)
                // Solo con suelo cargado: más lejos el muro quedaría en el aire.
                if (!_built.ContainsKey((spot.At, spot.Radius)) && spot.At.DistanceTo(player.Position)
                        < (spot.Radius >= StrongholdSettings.Radius ? StrongholdSettings.Show : OutpostSettings.PeopleRadius))
                    Build(spot);
            foreach (var site in _built.Values)
            {
                if (site.Pending.Count > 0) WallBuilder.Retry(site.Walls, site.Pending);
                // Solo se apunta un muro completo; el de un campamento se rehace igual cada vez.
                else if (site.Gated && _layout.Settle(Name(site.Shape.Center), site.Shape.Center, site.Walls.ToList<Entity>()))
                    site.Walls.Clear();
            }
        }

        public void Clear()
        {
            foreach (var key in _built.Keys.ToList()) Demolish(key);
        }

        private void Build(Wanted spot)
        {
            // Una entrada mira a la calle más cercana: por ahí se llega.
            double facing = Spawn.Road(spot.At, out var road, out _)
                ? Math.Atan2(road.Y - spot.At.Y, road.X - spot.At.X) : 0;
            var shape = new Enclosure(spot.At, spot.Radius, facing, true, CampMaterials.For(spot.At));
            if (!shape.Ready) return;
            bool stored = spot.Gated && _layout.Has(Name(spot.At));
            var pending = new List<(string, Vector3, float)>();
            var walls = stored ? new List<Prop>() : shape.Build(WallStyle.Civil, 0, pending,
                p => _built.Values.Any(s => s.Shape.Contains(p) || s.Shape.DistanceToWall(p) < 2f)
                    // La muralla de una base no amontona chatarra dentro del campamento vecino.
                    || spot.Gated && CampZones.Blocked(p));
            if (walls.Count == 0 && !stored) return;
            var site = _built[(spot.At, spot.Radius)] = new Site
            {
                Shape = shape, Gated = spot.Gated, Walls = walls,
                Towers = shape.Towers(),
                Decor = spot.Gated ? new List<Prop>() : CampDecor.Furnish(shape),
            };
            site.Pending.AddRange(pending);
        }

        private static string Name(Vector3 center) => $"muralla{(int)center.X};{(int)center.Y}";

        private static void Remove(List<Prop> props)
        {
            foreach (var prop in props.Where(p => p.Exists())) prop.Delete();
            props.Clear();
        }

        private void Demolish((Vector3, float) key)
        {
            var site = _built[key];
            foreach (var props in new[] { site.Walls, site.Towers, site.Decor }) Remove(props);
            _built.Remove(key);
        }
    }
}
