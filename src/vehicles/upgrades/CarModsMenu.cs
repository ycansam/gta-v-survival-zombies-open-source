using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Refuges;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// Menú de mejoras del vehículo personal: blindaje y tintado. A pie junto al coche el blindaje propio llega al 30 %
    /// (trabajo con barra de progreso); en el taller se compra por peldaños hasta el 100 %. El tinte vale en ambos sitios.
    /// </summary>
    internal sealed class CarModsMenu
    {
        private const float CloseDistance = 14f;

        private readonly VehicleUpgradeService _upgrades;
        private readonly MaterialLedger _ledger;
        private readonly ArmorWork _work = new ArmorWork();
        private readonly DropdownMenu _menu = new DropdownMenu();
        private readonly Action _paid;
        private readonly Action _openShop;
        private Vehicle _vehicle;
        private bool _workshop;
        private int _openedFrame, _closedFrame = -100;

        /// <param name="paid">Tras cobrar o cambiar algo: marca los baúles como modificados y guarda.</param>
        /// <param name="openShop">Abre la compra de vehículos Mad Max (solo en el taller).</param>
        public CarModsMenu(VehicleUpgradeService upgrades, MaterialLedger ledger, Action paid, Action openShop)
        {
            _upgrades = upgrades;
            _ledger = ledger;
            _paid = paid;
            _openShop = openShop;
        }

        public bool IsOpen => _menu.IsOpen;
        public bool Working => _work.Working;
        public Actions.ILongAction Work => _work;

        public void Dismiss()
        {
            if (_menu.IsOpen) Close();
        }

        /// <summary>Verdadero mientras está abierto o acaba de cerrarse (la misma pulsación no debe abrir otra cosa).</summary>
        public bool Busy => _menu.IsOpen || Game.FrameCount - _closedFrame < 8;

        public void Open(Vehicle vehicle, bool workshop)
        {
            _vehicle = vehicle;
            _workshop = workshop;
            _openedFrame = Game.FrameCount;
            string title = $"Mi vehículo - blindaje {_upgrades.Armor} %";
            _menu.Open(title, Options(), 440f, 190f, 0f);
        }

        public void Update(Ped player)
        {
            _work.Update(player);
            if (!_menu.IsOpen) return;
            if (_vehicle == null || !_vehicle.Exists() || player.IsInVehicle() || player.IsDead
                || _vehicle.Position.DistanceTo(player.Position) > (_workshop ? CloseDistance * 3f : CloseDistance)) { Close(); return; }
            var chosen = _menu.Update();
            if (Game.FrameCount == _openedFrame) return;
            if (!_menu.IsOpen) { _closedFrame = Game.FrameCount; return; }
            if (chosen == null || !chosen.Enabled) return;
            Close();
            Run(player, chosen.Id);
        }

        private void Close()
        {
            _menu.Close();
            _closedFrame = Game.FrameCount;
        }

        private List<DropdownOption> Options()
        {
            var list = new List<DropdownOption>();
            int armor = _upgrades.Armor, tint = _upgrades.Tint;
            if (_workshop)
            {
                list.Add(new DropdownOption { Id = "shop", Text = "Comprar vehículo Mad Max" });
                foreach (var step in VehicleUpgradeSettings.ShopArmor)
                {
                    var cost = VehicleUpgradeSettings.ShopPrice(armor, step.Level);
                    list.Add(Priced("armor" + step.Level, $"Blindar al {step.Level} %", step.Level <= armor ? "Ya lo tiene" : null, cost));
                }
            }
            else
            {
                string reason = armor >= VehicleUpgradeSettings.SelfArmorMax ? $"Por tu cuenta solo hasta {VehicleUpgradeSettings.SelfArmorMax} %: el resto, en el taller" : null;
                list.Add(Priced("self", $"Blindar tú mismo +{VehicleUpgradeSettings.SelfArmorStep} %", reason, VehicleUpgradeSettings.SelfArmorCost));
            }
            for (int level = 1; level < VehicleUpgradeSettings.TintCost.Length; level++)
                list.Add(Priced("tint" + level, "Cristales: " + VehicleUpgradeSettings.TintName[level].ToLowerInvariant(),
                    level == tint ? "Ya los tiene" : null, VehicleUpgradeSettings.TintCost[level]));
            if (tint > 0) list.Add(new DropdownOption { Id = "tint0", Text = "Quitar el tinte" });
            return list;
        }

        // Opción con su coste en el texto y, si falta algo, el motivo.
        private DropdownOption Priced(string id, string text, string blocked, (string Id, int Count)[] cost)
        {
            var lines = _ledger.Check(cost);
            string price = string.Join(" ", lines.Select(l => $"{l.Need} {l.Name.ToLowerInvariant()}"));
            string missing = lines.Where(l => !l.Met).Select(l => l.Name.ToLowerInvariant()).FirstOrDefault();
            return new DropdownOption
            {
                Id = id,
                Text = text,
                Shortcut = null,
                Reason = blocked ?? (missing != null ? $"Faltan materiales ({price}); te falta {missing}" : null),
            };
        }

        private void Run(Ped player, string id)
        {
            if (id == "shop") { _openShop(); return; }
            if (id == "self") BeginSelfArmor(player);
            else if (id.StartsWith("armor")) BuyArmor(int.Parse(id.Substring(5)));
            else if (id.StartsWith("tint")) Tint(int.Parse(id.Substring(4)));
        }

        private void BeginSelfArmor(Ped player)
        {
            var vehicle = _vehicle;
            _work.Begin(player, vehicle, VehicleUpgradeSettings.SelfArmorSeconds, () =>
            {
                int next = Math.Min(VehicleUpgradeSettings.SelfArmorMax, _upgrades.Armor + VehicleUpgradeSettings.SelfArmorStep);
                if (!_ledger.Pay(VehicleUpgradeSettings.SelfArmorCost)) return false;
                _upgrades.SetArmor(next);
                _paid();
                return true;
            });
        }

        private void BuyArmor(int level)
        {
            if (!_ledger.Pay(VehicleUpgradeSettings.ShopPrice(_upgrades.Armor, level))) { UltimoRefugio.Ui.Notices.Fail("Te faltan materiales."); return; }
            _upgrades.SetArmor(level);
            _paid();
            UltimoRefugio.Ui.Notices.Good($"Vehículo blindado al {level} %.");
        }

        private void Tint(int level)
        {
            if (!_ledger.Pay(VehicleUpgradeSettings.TintCost[level])) { UltimoRefugio.Ui.Notices.Fail("Te faltan materiales."); return; }
            _upgrades.SetTint(level);
            _paid();
            UltimoRefugio.Ui.Notices.Good(level == 0 ? "Cristales sin tinte." : "Cristales tintados: " + VehicleUpgradeSettings.TintName[level].ToLowerInvariant() + ".");
        }
    }
}
