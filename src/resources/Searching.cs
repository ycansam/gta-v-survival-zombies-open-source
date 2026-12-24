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

        public (bool Searched, bool Rewarded) State(int handle) => (_searched.Contains(handle), _rewarded.Contains(handle));

        /// <summary>Cadáver recargado: lo ya registrado sigue registrado y no vuelve a premiar.</summary>
        public void Restore(int handle, bool searched, bool rewarded)
        {
            if (searched) _searched.Add(handle);
            else _searched.Remove(handle);
            if (rewarded) _rewarded.Add(handle);
            else _rewarded.Remove(handle);
        }

        public void Update(Ped player)
        {
            _candidate = null;
            if (player.IsInVehicle()) return;
            _candidate = World.GetNearbyPeds(player, BodyReach)
                .FirstOrDefault(p => p.IsHuman && p.IsDead && !_searched.Contains(p.Handle));
        }

        /// <param name="clothing">Prenda que aparece a veces en el cuerpo (nula si no); se sortea una vez por cadáver.</param>
        public bool Search(Ped player, CorpseMenu menu, SearchSession search, System.Func<ItemStack> clothing)
        {
            if (Prompt == null) return false;
            var body = _candidate;
            search.Begin(player, new SearchRequest
            {
                Title = "Registrando cadáver", At = body.Position, Kind = SearchKind.Corpse,
                Valid = () => body.Exists(),
                Done = () => Open(body, menu, clothing),
            });
            return true;
        }

        private void Open(Ped body, CorpseMenu menu, System.Func<ItemStack> clothing)
        {
            _searched.Add(body.Handle);
            _candidate = null;
            // Armas que lleva (Arsenal) y objetos guardados al morir (DeathDrops); nada cae al suelo.
            var carried = Arsenal.Withdraw(body).Select(w => LootEntry.Gun(w, Spawn.Next(8, 31))).ToList();
            var entries = carried.Concat(_drops.Take(body)).ToList();
            if (_rewarded.Add(body.Handle))
            {
                if (_community.Has(Skill.Saqueador)) _inventory.Materials += 1;
                if (clothing() is ItemStack garment) entries.Add(LootEntry.Of(garment));
            }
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
