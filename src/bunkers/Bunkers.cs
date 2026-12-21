using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Items;
using UltimoRefugio.Spawning;
using UltimoRefugio.Weapons;

namespace UltimoRefugio.Bunkers
{
    /// <summary>
    /// Búnkeres militares abandonados. El juego no abre sus interiores en modo historia, así que cada uno
    /// es un recinto exterior (contenedor, sacos y cajas). El botín se deja una sola vez, al llegar,
    /// y la zona cuenta como punto caliente de infectados (`WorldSettings.Hotspots`).
    /// </summary>
    internal sealed class Bunkers
    {
        private static readonly (string Model, float X, float Y, float Heading)[] Layout =
        {
            ("prop_container_ld2", 0f, 0f, 0f), ("prop_mil_crate_01", -4f, 3f, 20f), ("prop_mil_crate_01", 4f, 3.5f, -15f),
            ("prop_mil_crate_02", -3.5f, -4f, 70f), ("prop_sandbag_01", 6f, 0f, 90f), ("prop_sandbag_01", 6f, 1.2f, 90f),
            ("prop_sandbag_01", -6f, 0f, 90f), ("prop_sandbag_01", -6f, 1.2f, 90f), ("prop_barrel_01a", 3f, -3f, 0f),
        };

        private readonly WorldItems _items;
        private readonly WorldWeapons _weapons;
        private readonly Dictionary<int, List<Prop>> _built = new Dictionary<int, List<Prop>>();
        private readonly HashSet<int> _opened = new HashSet<int>();
        private int _next;

        public Bunkers(WorldItems items, WorldWeapons weapons)
        {
            _items = items;
            _weapons = weapons;
        }

        public int Opened => _opened.Count;

        public string SaveLine => "bunkers=" + string.Join(",", _opened);

        public void Restore(IEnumerable<string> entries)
        {
            foreach (var entry in entries)
                if (int.TryParse(entry, out int index)) _opened.Add(index);
        }

        public void Mark()
        {
            foreach (var site in BunkerSites.All)
            {
                var blip = World.CreateBlip(site.Position);
                blip.Sprite = BlipSprite.Standard;
                blip.Color = BlipColor.Red;
                blip.Scale = 0.9f;
                blip.Name = site.Name;
                blip.IsShortRange = true;
                Diagnostics.Discovery.Track(blip, site.Position);
            }
        }

        public void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + 1000;
            for (int i = 0; i < BunkerSites.All.Length; i++)
            {
                var site = BunkerSites.All[i];
                float distance = site.Position.DistanceTo2D(player.Position);
                bool built = _built.ContainsKey(i);
                if (distance < BunkerSites.ShowRadius && !built) Build(i, site);
                else if (distance > BunkerSites.ShowRadius + 80f && built) Remove(i);
            }
        }

        public void Clear()
        {
            foreach (int i in _built.Keys.ToList()) Remove(i);
        }

        private void Build(int index, BunkerSites.Site site)
        {
            if (!Spawn.Ground(site.Position, out var ground)) return;
            var props = new List<Prop>();
            foreach (var part in Layout)
            {
                var at = ground + new Vector3(part.X, part.Y, 0f);
                if (!Spawn.Ground(at, out var floor)) continue;
                var prop = Spawn.Prop(part.Model, floor, part.Heading);
                if (prop != null) props.Add(prop);
            }
            if (props.Count == 0) return;
            _built[index] = props;
            if (_opened.Add(index)) Stock(site, ground);
        }

        // El botín se apunta como abierto antes de soltarlo: no se repite al volver.
        private void Stock(BunkerSites.Site site, Vector3 ground)
        {
            var roller = new LootRoller(() => Spawn.Range(0f, 1f));
            float quality = 0.5f + 0.15f * site.Level;
            int count = 5 + site.Level * 2;
            for (int i = 0; i < count; i++)
            {
                var stack = roller.Roll(LootPlace.Bunker, quality);
                if (stack == null) continue;
                double angle = i * 2.4;
                var spot = ground + new Vector3((float)System.Math.Cos(angle), (float)System.Math.Sin(angle), 0f) * (2.2f + 0.35f * i);
                Spawn.Ground(spot, out var floor);
                _items.Drop(stack, floor == Vector3.Zero ? ground : floor);
            }
            // Armas militares: casi nunca cargadas.
            uint[] guns = { (uint)WeaponHash.CarbineRifle, (uint)WeaponHash.AssaultRifle, (uint)WeaponHash.SpecialCarbine,
                (uint)WeaponHash.MarksmanRifle, (uint)WeaponHash.CombatMG };
            for (int i = 0; i < site.Level; i++)
                _weapons.DropAt(new WeaponData { Id = guns[Spawn.Next(0, guns.Length)], Ammo = Spawn.Next(0, 100) < 80 ? 0 : 10 },
                    ground + new Vector3(-1.5f + i * 1.5f, 5f, 0.1f));
        }

        private void Remove(int index)
        {
            foreach (var prop in _built[index]) if (prop.Exists()) prop.Delete();
            _built.Remove(index);
        }
    }
}
