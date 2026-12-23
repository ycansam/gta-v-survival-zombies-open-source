using System.Collections.Generic;
using System.Linq;
using GTA;
using UltimoRefugio.Bag;
using UltimoRefugio.Config;
using UltimoRefugio.Search;
using UltimoRefugio.Items;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Resources
{
    /// <summary>Registrar cadáveres, una vez cada uno. Los vehículos los gestiona <c>Vehicles.CarWork</c>.</summary>
    internal sealed class Searching
    {
        private const float BodyReach = 2f;

        private readonly HashSet<int> _searched = new HashSet<int>();
        private readonly Inventory _inventory;
        private readonly Community _community;
        private readonly DeathDrops _drops;
        private readonly HashSet<int> _rewarded = new HashSet<int>();
        private Ped _candidate;

        public Searching(Inventory inventory, Community community, DeathDrops drops)
        {
            _drops = drops;
            _inventory = inventory;
            _community = community;
        }

        /// <summary>Qué se puede registrar ahora, para el aviso en pantalla.</summary>
        public string Prompt => _candidate == null || !_candidate.Exists() ? null
            : "Pulsa ~INPUT_CONTEXT~ para registrar el cadáver";

        public GTA.Math.Vector3 PromptAt => _candidate == null || !_candidate.Exists() ? GTA.Math.Vector3.Zero
            : _candidate.Position + new GTA.Math.Vector3(0f, 0f, 0.5f);

        public void Update(Ped player)
        {
            _candidate = null;
            if (player.IsInVehicle()) return;
            _candidate = World.GetNearbyPeds(player, BodyReach)
                .FirstOrDefault(p => p.IsHuman && p.IsDead && !_searched.Contains(p.Handle));
        }

        public bool Search(Ped player, CorpseMenu menu, SearchSession search, System.Action after)
        {
            if (Prompt == null) return false;
            var body = _candidate;
            search.Begin(player, new SearchRequest
            {
                Title = "Registrando cadáver", At = body.Position, Kind = SearchKind.Corpse,
                Valid = () => body.Exists(),
                Done = () => { Open(body, menu); after(); },
            });
            return true;
        }

        private void Open(Ped body, CorpseMenu menu)
        {
            _searched.Add(body.Handle);
            _candidate = null;
            // Armas que lleva (Arsenal) y objetos guardados al morir (DeathDrops); nada cae al suelo.
            var carried = Arsenal.Withdraw(body).Select(w =>
            {
                var gun = LootEntry.Gun(w, Spawn.Next(8, 31));
                gun.Condition = ItemCondition.Roll(Spawn.Next(0, 100) / 100.0, 0.3f);
                return gun;
            }).ToList();
            var entries = carried.Concat(_drops.Take(body.Handle)).ToList();
            if (_rewarded.Add(body.Handle) && _community.Has(Skill.Saqueador)) _inventory.Materials += 1;
            if (entries.Count == 0) { UltimoRefugio.Ui.Notices.Info("No queda nada útil."); return; }
            menu.Open(entries, rest =>
            {
                if (rest.Count == 0) return;
                // Lo que no se coja se queda en el cuerpo, que se puede volver a registrar.
                Arsenal.Return(body, rest.Where(e => e.Weapon.HasValue && carried.Contains(e)).Select(e => e.Weapon.Value));
                _drops.Store(body.Handle, rest.Where(e => !carried.Contains(e)));
                _searched.Remove(body.Handle);
            });
        }
    }
}
