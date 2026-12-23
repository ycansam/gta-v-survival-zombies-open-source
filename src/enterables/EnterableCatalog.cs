using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Items;

namespace UltimoRefugio.Enterables
{
    /// <summary>Todos los sitios entrables: la tabla fija, los del catálogo de interiores y las casas halladas por el camino.</summary>
    internal sealed class EnterableCatalog
    {
        private readonly List<EnterableSite> _sites = new List<EnterableSite>();
        private int _generated;

        public IReadOnlyList<EnterableSite> All => _sites;
        public int Fixed { get; private set; }
        public int FromCatalog { get; private set; }

        public EnterableCatalog(string interiorsCsv)
        {
            InteriorCatalog.Load(interiorsCsv);
            var direct = LoadDirect(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(interiorsCsv) ?? "", "directos.txt"));
            foreach (var site in EnterableTable.Build()) { site.Direct = direct.Contains(site.Id); Add(site); }
            Fixed = _sites.Count;
            if (Diagnostics.Switches.On(EnterableSettings.SwitchOnline)) AddCatalog();
            FromCatalog = _sites.Count - Fixed;
        }

        public EnterableSite Find(string id) => _sites.FirstOrDefault(s => s.Id == id);

        /// <summary>Una casa nueva hallada por el camino; falso si ya hay una puerta cerca o se llegó al tope.</summary>
        public bool AddHouse(Vector3 door)
        {
            if (_generated >= EnterableSettings.MaxGenerated || _sites.Any(s => s.Door.DistanceTo2D(door) < 8f)) return false;
            int hash = (int)door.X * 7919 + (int)door.Y;
            var site = new EnterableSite
            {
                Id = $"c{(int)door.X}_{(int)door.Y}", Name = "la casa", Place = LootPlace.Home, Door = door, Generated = true,
                Quality = 0.1f + 0.4f * (Math.Abs(hash) % 100) / 100f, Infected = 1 + Math.Abs(hash) % 2,
            };
            _generated++;
            return Add(site);
        }

        private bool Add(EnterableSite site)
        {
            site.Destination = ToDef(site.Generated ? SiteInteriors.Apartment : SiteInteriors.For(site.Id));
            _sites.Add(site);
            return true;
        }

        // Cada interior del catálogo con puerta es un sitio: el tipo manda el botín y los infectados.
        private void AddCatalog()
        {
            foreach (var def in InteriorCatalog.All.Where(d => d.Playable && d.Door.HasValue))
            {
                var (place, quality, infected, label) = Profile(def.Type);
                var door = def.Door.Value;
                _sites.Add(new EnterableSite
                {
                    Id = def.Id, Name = $"{label} ({def.Name})", Place = place, Quality = quality, Infected = infected,
                    Door = door, DoorNeedsGround = float.IsNaN(door.Z), Interior = def, Direct = def.Direct,
                    Destination = ToDef(SiteInteriors.For(def.Id)),
                });
            }
        }

        internal static InteriorDef ToDef(InteriorPoint point)
        {
            if (point == null) return null;
            var at = new GTA.Math.Vector3(point.X, point.Y, point.Z);
            return new InteriorDef { Id = point.Ymap, Name = point.Mlo, Center = at, Landing = at, Ipls = point.Ipls, Playable = true, Origin = "destino" };
        }

        // Ids de sitios que el juego ya deja entrar andando; sin archivo no hay ninguno (todos con aviso y teletransporte).
        private static HashSet<string> LoadDirect(string path)
        {
            var ids = new HashSet<string>();
            if (!System.IO.File.Exists(path)) return ids;
            foreach (string raw in System.IO.File.ReadAllLines(path))
            {
                string id = raw.Trim();
                if (id.Length > 0 && !id.StartsWith("#")) ids.Add(id);
            }
            return ids;
        }

        private static (LootPlace Place, float Quality, int Infected, string Label) Profile(string type)
        {
            switch (type)
            {
                case "vivienda": return (LootPlace.Home, 0.5f, 2, "vivienda");
                case "oficina": return (LootPlace.Office, 0.5f, 2, "oficina");
                case "garaje": return (LootPlace.Garage, 0.4f, 1, "garaje");
                case "taller": return (LootPlace.Workshop, 0.35f, 1, "taller");
                case "almacen": return (LootPlace.Warehouse, 0.45f, 2, "almacén");
                case "club": return (LootPlace.Bar, 0.5f, 3, "club");
                case "casino": return (LootPlace.Shop, 0.7f, 3, "casino");
                case "banco": return (LootPlace.Office, 0.8f, 3, "banco");
                case "tienda": return (LootPlace.Supermarket, 0.3f, 1, "tienda");
                case "hospital": return (LootPlace.Hospital, 0.55f, 4, "hospital");
                case "comisaria": return (LootPlace.Police, 0.7f, 3, "comisaría");
                case "gasolinera": return (LootPlace.Station, 0.3f, 1, "gasolinera");
                // Cualquier tipo nuevo o desconocido del CSV también da botín.
                default: return (LootPlace.Other, 0.4f, 2, type);
            }
        }
    }
}
