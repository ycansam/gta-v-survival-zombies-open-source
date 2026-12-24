using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Bag;
using UltimoRefugio.Config;
using UltimoRefugio.Search;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Resources
{
    /// <summary>Cajas fijas en cada zona; una vez vaciadas tardan en reponerse.</summary>
    internal sealed class Scavenging
    {
        private const string Fallback = "prop_box_ammo03a";

        // Cada tipo de zona tiene sus propios bultos.
        private static string[] Models(LootKind kind)
        {
            switch (kind)
            {
                case LootKind.Comida: return new[] { "prop_cs_shopping_bag", "prop_cs_cardbox_01", Fallback };
                case LootKind.Medicinas:
                case LootKind.Hospital: return new[] { "prop_ld_health_pack", "prop_cs_cardbox_01" };
                case LootKind.Materiales: return new[] { "prop_tool_box_04", "prop_cs_cardbox_01" };
                default: return new[] { "prop_box_guncase_01a", Fallback };
            }
        }

        private readonly Dictionary<int, (Prop Prop, Blip Blip)> _crates = new Dictionary<int, (Prop, Blip)>();
        private readonly Dictionary<int, int> _emptyUntil = new Dictionary<int, int>();
        private readonly List<Blip> _zoneBlips = new List<Blip>();
        private readonly Inventory _inventory;
        private readonly Community _community;
        private readonly Items.WorldItems _world;

        private readonly Dictionary<int, LootZone> _zones = new Dictionary<int, LootZone>();

        public Scavenging(Inventory inventory, Community community, Items.WorldItems world)
        {
            _world = world;
            for (int i = 0; i < LootSettings.Zones.Count; i++) _zones[i] = LootSettings.Zones[i];
            _inventory = inventory;
            _community = community;
        }

        /// <summary>Cajas vacías como "id:segundos que faltan", para el guardado.</summary>
        public string SaveLine => "looted=" + string.Join(",", _emptyUntil
            .Where(p => p.Value > Game.GameTime).Select(p => $"{p.Key}:{(p.Value - Game.GameTime) / 1000}"));

        public void Restore(IEnumerable<string> entries)
        {
            foreach (var parts in entries.Select(e => e.Split(':')))
                if (parts.Length == 2 && int.TryParse(parts[0], out int id) && int.TryParse(parts[1], out int seconds))
                    _emptyUntil[id] = Game.GameTime + seconds * 1000;
        }

        /// <summary>Provisiones que no salen en el mapa: hay que encontrarlas.</summary>
        public void AddZone(int key, LootZone zone) => _zones[key] = zone;

        public void Mark()
        {
            foreach (var zone in LootSettings.Zones)
            {
                var blip = World.CreateBlip(zone.Position);
                Diagnostics.Discovery.Track(blip, zone.Position);
                blip.Sprite = BlipSprite.Standard;
                blip.Color = Colour(zone.Kind);
                blip.Scale = 0.6f;
                blip.Name = $"Saqueo: {zone.Kind}";
                blip.IsShortRange = true;
                _zoneBlips.Add(blip);
            }
        }

        public void Update(Ped player)
        {
            foreach (var pair in _zones)
            {
                int z = pair.Key;
                var zone = pair.Value;
                bool near = zone.Position.DistanceTo(player.Position) < LootSettings.ShowRadius;
                for (int i = 0; i < (zone.Indoor ? 3 : LootSettings.CratesPerZone); i++)
                {
                    int id = z * 100 + i;
                    bool empty = _emptyUntil.TryGetValue(id, out int until) && Game.GameTime < until;
                    if (near && !empty && !_crates.ContainsKey(id)) Place(id, zone, i);
                    else if (!near && _crates.ContainsKey(id)) Remove(id);
                }
            }
        }

        public bool InReach(Ped player) => Reachable(player) >= 0;

        /// <summary>Dónde está la caja a mano, para el aviso flotante.</summary>
        public Vector3 PromptAt(Ped player) { int id = Reachable(player); return id < 0 ? player.Position : _crates[id].Prop.Position + new Vector3(0f, 0f, 0.8f); }

        /// <summary>Empieza a registrar la caja a mano; <paramref name="clothing"/> da la prenda que a veces hay dentro.</summary>
        public void Loot(Ped player, LootMenu menu, SearchSession search, System.Func<Items.ItemStack> clothing)
        {
            int id = Reachable(player);
            if (id < 0) return;
            var at = _crates[id].Prop.Position;
            search.Begin(player, new SearchRequest
            {
                Title = $"Registrando caja: {_zones[id / 100].Kind}", At = at, Kind = SearchKind.Crate,
                Valid = () => _crates.TryGetValue(id, out var c) && c.Prop.Exists(),
                Done = () => Open(player, menu, id, clothing),
            });
        }

        private void Open(Ped player, LootMenu menu, int id, System.Func<Items.ItemStack> clothing)
        {
            var crate = _crates[id].Prop.Position;
            var stacks = LootTable.Give(_zones[id / 100].Kind, player, out string note);
            if (clothing() is Items.ItemStack garment) stacks.Add(garment);
            // Un saqueador encuentra además materiales.
            if (_community.Has(Skill.Saqueador)) _inventory.Materials += 1;
            _emptyUntil[id] = Game.GameTime + LootSettings.RefillMs;
            Remove(id);
            if (stacks.Count == 0) { UltimoRefugio.Ui.Notices.Info(note ?? "La caja estaba vacía."); return; }
            menu.Open($"Caja: {_zones[id / 100].Kind}", crate, stacks.Select(LootEntry.Of), note);
        }

        public void Clear()
        {
            foreach (int id in _crates.Keys.ToList()) Remove(id);
            foreach (var blip in _zoneBlips.Where(b => b.Exists())) blip.Delete();
            _zoneBlips.Clear();
        }

        private int Reachable(Ped player)
        {
            foreach (var pair in _crates)
                if (pair.Value.Prop.Exists()
                    && pair.Value.Prop.Position.DistanceTo(player.Position) < SurvivalSettings.InteractRadius) return pair.Key;
            return -1;
        }

        private void Place(int id, LootZone zone, int index)
        {
            // Mismo hueco cada vez: en espiral alrededor de la entrada.
            double angle = index * 2.4;
            var near = zone.Position + new Vector3((float)System.Math.Cos(angle), (float)System.Math.Sin(angle), 0f) * (zone.Indoor ? 0.8f + index * 0.6f : 2f + index * 1.4f);
            var point = World.GetSafeCoordForPed(near, false, 16);
            if (zone.Indoor && point == Vector3.Zero) Spawn.Ground(near, out point);
            if (point == Vector3.Zero || !zone.Indoor && Spawn.InFace(point) || zone.Indoor && Scenario.Indoors.At(point) == 0) return;
            var models = Models(zone.Kind);
            var prop = Spawn.Prop(models[index % models.Length], point, index * 47f)
                ?? Spawn.Prop(Fallback, point, index * 47f);
            if (prop == null) return;
            var blip = prop.AddBlip();
            blip.Color = Colour(zone.Kind);
            blip.Scale = 0.5f;
            blip.Name = $"Caja: {zone.Kind}";
            _crates[id] = (prop, blip);
        }

        private void Remove(int id)
        {
            var (prop, blip) = _crates[id];
            UltimoRefugio.Diagnostics.Breadcrumb.Step("quitar caja " + id);
            if (blip.Exists()) blip.Delete();
            if (prop.Exists()) prop.Delete();
            _crates.Remove(id);
        }

        private static BlipColor Colour(LootKind kind)
        {
            switch (kind)
            {
                case LootKind.Comida: return BlipColor.Green;
                case LootKind.Medicinas:
                case LootKind.Hospital: return BlipColor.White;
                case LootKind.Armas:
                case LootKind.Policia:
                case LootKind.Militar: return BlipColor.Orange;
                default: return BlipColor.Purple;
            }
        }
    }
}
