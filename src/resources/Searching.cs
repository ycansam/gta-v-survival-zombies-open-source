using System.Collections.Generic;
using System.Linq;
using GTA;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Resources
{
    /// <summary>Registrar cadáveres y vehículos abandonados, una vez cada uno.</summary>
    internal sealed class Searching
    {
        private const float BodyReach = 2f, VehicleReach = 3.5f;

        private readonly HashSet<int> _searched = new HashSet<int>();
        private readonly Inventory _inventory;
        private readonly Community _community;
        private Entity _candidate;

        public Searching(Inventory inventory, Community community)
        {
            _inventory = inventory;
            _community = community;
        }

        /// <summary>Qué se puede registrar ahora, para el aviso en pantalla.</summary>
        public string Prompt => _candidate == null || !_candidate.Exists() ? null
            : _candidate is Ped ? "Pulsa ~INPUT_CONTEXT~ para registrar el cadáver"
            : "Pulsa ~INPUT_CONTEXT~ para registrar el vehículo";

        public void Update(Ped player)
        {
            _candidate = null;
            if (player.IsInVehicle()) return;
            _candidate = World.GetNearbyPeds(player, BodyReach)
                .FirstOrDefault(p => p.IsHuman && p.IsDead && !_searched.Contains(p.Handle));
            if (_candidate == null)
                _candidate = World.GetNearbyVehicles(player, VehicleReach)
                    .FirstOrDefault(v => v.Driver == null && !_searched.Contains(v.Handle));
        }

        public bool Search(Ped player, int room)
        {
            if (Prompt == null) return false;
            _searched.Add(_candidate.Handle);
            bool body = _candidate is Ped;
            int weapons = _candidate is Ped dead ? Arsenal.Loot(dead, player, room) : 0;
            if (weapons > 0) GTA.UI.Notification.Show(weapons == 1 ? "Te quedas su arma." : $"Te quedas sus {weapons} armas.");
            _candidate = null;
            string found = Roll(player, body);
            if (_community.Has(Skill.Saqueador)) _inventory.Materials += 1;
            GTA.UI.Notification.Show(found == null ? "No queda nada útil." : $"Has encontrado {found}.");
            return true;
        }

        // Los cadáveres llevan más balas y vendas; los vehículos, más víveres y piezas.
        private string Roll(Ped player, bool body)
        {
            int roll = Spawn.Next(0, 100);
            if (roll < 25) return null;
            if (roll < 45)
            {
                player.Weapons.Give(WeaponHash.Pistol, body ? 24 : 12, false, true);
                return "munición";
            }
            if (roll < 57) { _inventory.Food += 1; return "algo de comida"; }
            if (roll < 69) { _inventory.Water += 1; return "una botella de agua"; }
            if (roll < 79) { _inventory.Medicine += 1; return "vendas"; }
            if (body || roll < 90) { _inventory.Materials += 2; return "materiales"; }
            _inventory.Fuel += 1;
            return "una garrafa de gasolina";
        }
    }
}
