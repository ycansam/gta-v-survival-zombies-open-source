using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Menus;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Camps
{
    // Los tres primeros los usa el mercado de campamento por posición: los nuevos, siempre al final.
    internal enum Stall { Armas, Comida, Trueque, Bar, Verduras, Farmacia, Chatarra }

    /// <summary>Compraventa en los puestos del campamento; la moneda son los objetos: cada uno vale lo que dice su ficha y los raros valen más.</summary>
    internal sealed class TradeMenu
    {
        private const float Reach = 3f;

        private sealed class Deal
        {
            public string Label;
            /// <summary>Valor en objetos que cuesta; negativo si te pagan (en chatarra).</summary>
            public int Price;
            /// <summary>Entrega lo comprado o retira lo vendido; falso si no se puede.</summary>
            public Func<Ped, bool> Do;
            /// <summary>La venta retira un arma de las manos.</summary>
            public bool TakesGun;
        }

        /// <summary>Lo fija el arranque: deja al día la vida que el mod lleva de cada vehículo.</summary>
        public static Action<Vehicle> Repaired { get; set; } = v => { };

        private readonly Inventory _inventory;
        private readonly Panel _panel = new Panel();
        private List<Deal> _deals;
        private Stall _stall;
        private Vector3 _front;
        private string _title;
        private Func<int> _left;
        private Action _use;
        private Func<bool> _valid;

        public TradeMenu(Inventory inventory) => _inventory = inventory;

        public bool IsOpen => _deals != null;

        public void Open(Stall stall, Vector3 front)
        {
            _stall = stall;
            _front = front;
            _title = null;
            _left = null;
            _use = null;
            _valid = null;
            _deals = Offer(stall);
            _panel.Reset();
        }

        /// <summary>El puesto es un camión parado: tiene existencias y deja de valer cuando arranca.</summary>
        public void OpenTruck(Stall stall, Vector3 front, string title, Func<int> left, Action use, Func<bool> valid)
        {
            Open(stall, front);
            _title = title;
            _left = left;
            _use = use;
            _valid = valid;
        }

        public void Close() => _deals = null;

        public void Update(Ped player)
        {
            if (!IsOpen) return;
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            _panel.Navigate(_deals.Count);
            var rows = _deals.Select(d => d.Price > 0 ? $"{d.Label}   (-{d.Price})" : $"{d.Label}   (+{-d.Price})").ToList();
            var info = new List<string> { $"Valor de tus objetos: {_inventory.Wealth}  (se paga con lo más barato)", $"{UltimoRefugio.Ui.InputGlyphs.Accept}: cerrar trato    {UltimoRefugio.Ui.InputGlyphs.Cancel}: salir" };
            if (_left != null) info.Insert(1, $"Existencias del camión: {_left()}");
            _panel.Draw(_title ?? Title(_stall), rows, info);
            if (Panel.Cancelled || _valid != null && !_valid() || player.Position.DistanceTo2D(_front) > Reach || player.IsDead) Close();
            else if (Panel.Accepted) Strike(_deals[_panel.Selected], player);
        }

        private void Strike(Deal deal, Ped player)
        {
            if (deal.Price > _inventory.Wealth)
                UltimoRefugio.Ui.Notices.Fail($"Te faltan {deal.Price - _inventory.Wealth} de valor en objetos.");
            else if (deal.Price > 0 && _left != null && _left() <= 0) UltimoRefugio.Ui.Notices.Fail("El camión se ha quedado sin existencias.");
            // Primero se cobra (o se entrega) y todo o nada: lo comprado no sirve para pagarse y lo que no cabe no se cobra.
            else if (!Items.Exchange.Atomic(_inventory.Slots, () => Settle(deal, player)))
                UltimoRefugio.Ui.Notices.Fail("No puedes hacer ese trato ahora: comprueba que te cabe.");
            else
            {
                if (deal.Price > 0) _use?.Invoke();
                UltimoRefugio.Ui.Notices.Good("Trato hecho.");
            }
        }

        private bool Settle(Deal deal, Ped player)
        {
            if (deal.Price > 0) return _inventory.Pay(deal.Price) && deal.Do(player);
            var pay = new Items.ItemStack(Items.ItemCatalog.Get("scrap"), -deal.Price);
            // El arma vendida no se puede devolver: la chatarra tiene que caber antes de entregarla.
            if (deal.TakesGun && !_inventory.Slots.CanAdd(pay)) return false;
            return deal.Do(player) && (pay.Count == 0 || _inventory.Slots.TryAdd(pay));
        }

        private static string Title(Stall stall)
        {
            switch (stall)
            {
                case Stall.Bar: return "Barra del bar";
                case Stall.Verduras: return "Puesto de verduras";
                case Stall.Farmacia: return "Farmacia";
                case Stall.Chatarra: return "Chatarrería";
                default: return $"Puesto de {stall.ToString().ToLowerInvariant()}";
            }
        }

        private List<Deal> Offer(Stall stall)
        {
            var i = _inventory;
            var torch = new Deal
            {
                Label = "Linterna", Price = 3,
                Do = p =>
                {
                    if (p.Weapons.HasWeapon(WeaponHash.Flashlight)) return false;
                    p.Weapons.Give(WeaponHash.Flashlight, 1, false, true);
                    return true;
                },
            };
            if (stall == Stall.Bar) return new List<Deal>
            {
                Stock("Agua de lluvia hervida", 1, ("water_bottle", 1)),
                Stock("Café de puchero (+1 comida, +1 agua)", 2, ("food_can", 1), ("water_bottle", 1)),
                new Deal { Label = "Licor casero (recupera algo de salud)", Price = 2, Do = p => Heal(p, 25) },
                Trade("Vender 2 de agua", -1, () => i.Water >= 2, () => i.Water -= 2),
            };
            if (stall == Stall.Verduras) return new List<Deal>
            {
                Stock("Fruta del día (1 ración)", 1, ("food_can", 1)),
                Stock("Cesta del huerto (3 raciones)", 2, ("food_can", 3)),
                Trade("Vender 3 raciones", -1, () => i.Food >= 3, () => i.Food -= 3),
            };
            if (stall == Stall.Farmacia) return new List<Deal>
            {
                new Deal { Label = "Analgésicos (1)", Price = 4, Do = p => Give("painkillers") },
                new Deal { Label = "Botiquín (1)", Price = 14, Do = p => Give("medkit") },
                new Deal { Label = "Antibióticos (1)", Price = 30, Do = p => Give("antibiotics") },
                Stock("Vendas (1 medicina)", 4, ("bandage", 1)),
                Stock("Botiquín (3 medicinas)", 10, ("bandage", 3)),
                new Deal { Label = "Cura completa", Price = 3, Do = p => Heal(p, p.MaxHealth) },
                Trade("Vender 1 medicina", -2, () => i.Medicine >= 1, () => i.Medicine--),
            };
            if (stall == Stall.Chatarra) return new List<Deal>
            {
                new Deal { Label = "Reparar el vehículo", Price = 4, Do = Repair },
                new Deal { Label = "Blindaje de chapa (aguanta mucho más a los infectados)", Price = 20, Do = Armour },
                new Deal { Label = "Protecciones: ruedas y cristales reforzados", Price = 12, Do = Protect },
                new Deal { Label = "Pintura apocalíptica (óxido y barro)", Price = 3, Do = Weather },
                new Deal { Label = "Comprar una camioneta apocalíptica", Price = 45, Do = BuyTruck },
                torch,
                Stock("Bidón de gasolina", 3, ("fuel_can", 1)),
                new Deal { Label = "Chapas de blindaje (chaleco)", Price = 6, Do = p => { if (p.Armor >= 50) return false; p.Armor = 50; return true; } },
                Trade("Vender 1 bidón", -1, () => i.Fuel >= 1, () => i.Fuel--),
                new Deal { Label = "Vender el arma blanca en la mano", Price = -1, TakesGun = true, Do = p => Sell(p, false) },
            };
            if (stall == Stall.Armas) return new List<Deal>
            {
                torch,
                Buy("Pistola y 36 balas", 8, p => p.Weapons.Give(WeaponHash.Pistol, 36, false, true)),
                Buy("Escopeta y 16 cartuchos", 14, p => p.Weapons.Give(WeaponHash.PumpShotgun, 16, false, true)),
                Buy("Machete", 2, p => p.Weapons.Give(WeaponHash.Machete, 1, false, true)),
                new Deal { Label = "Munición para el arma en la mano", Price = 3, Do = Refill },
                new Deal { Label = "Vender el arma de fuego en la mano", Price = -5, TakesGun = true, Do = p => Sell(p, true) },
                new Deal { Label = "Vender el arma blanca en la mano", Price = -1, TakesGun = true, Do = p => Sell(p, false) },
            };
            if (stall == Stall.Comida) return new List<Deal>
            {
                Stock("2 raciones", 2, ("food_can", 2)),
                Stock("2 de agua", 2, ("water_bottle", 2)),
                Trade("Vender 2 raciones", -1, () => i.Food >= 2, () => i.Food -= 2),
                Trade("Vender 2 de agua", -1, () => i.Water >= 2, () => i.Water -= 2),
            };
            return new List<Deal>
            {
                torch,
                Stock("1 medicina", 4, ("bandage", 1)),
                Stock("1 bidón de gasolina", 3, ("fuel_can", 1)),
                Trade("Vender 1 medicina", -2, () => i.Medicine >= 1, () => i.Medicine--),
                Trade("Vender 1 bidón", -1, () => i.Fuel >= 1, () => i.Fuel--),
            };
        }

        private static Deal Buy(string label, int price, Action<Ped> give) =>
            new Deal { Label = label, Price = price, Do = p => { give(p); return true; } };

        private Deal Stock(string label, int price, params (string Id, int Count)[] items) =>
            new Deal { Label = label, Price = price, Do = p => items.All(it => _inventory.Slots.TryAdd(new Items.ItemStack(Items.ItemCatalog.Get(it.Id), it.Count))) };

        private static Deal Trade(string label, int price, Func<bool> has, Action take) =>
            new Deal { Label = label, Price = price, Do = p => { if (!has()) return false; take(); return true; } };

        private bool Give(string id) => _inventory.Slots.TryAdd(new Items.ItemStack(Items.ItemCatalog.Get(id)));

        private static Vehicle Garage(Ped player) =>
            player.CurrentVehicle ?? World.GetClosestVehicle(player.Position, 8f);

        private static bool Repair(Ped player)
        {
            var vehicle = Garage(player);
            if (vehicle == null) return false;
            Function.Call(Hash.SET_VEHICLE_FIXED, vehicle);
            Function.Call(Hash.SET_VEHICLE_DEFORMATION_FIXED, vehicle);
            Repaired(vehicle);
            return true;
        }

        private static bool Armour(Ped player)
        {
            var vehicle = Garage(player);
            if (vehicle == null || Vehicles.VehicleDamage.Reinforced.Contains(vehicle.Handle)) return false;
            Vehicles.VehicleDamage.Reinforced.Add(vehicle.Handle);
            Function.Call(Hash.SET_VEHICLE_MOD_KIT, vehicle, 0);
            Function.Call(Hash.SET_VEHICLE_MOD, vehicle, 16, 2, false);
            return true;
        }

        private static bool Protect(Ped player)
        {
            var vehicle = Garage(player);
            if (vehicle == null) return false;
            Function.Call(Hash.SET_VEHICLE_TYRES_CAN_BURST, vehicle, false);
            Function.Call(Hash.SET_VEHICLE_WHEELS_CAN_BREAK, vehicle, false);
            return true;
        }

        private static bool Weather(Ped player)
        {
            var vehicle = Garage(player);
            if (vehicle == null) return false;
            Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, vehicle, 110, 70, 40);
            Function.Call(Hash.SET_VEHICLE_CUSTOM_SECONDARY_COLOUR, vehicle, 60, 55, 50);
            Function.Call(Hash.SET_VEHICLE_DIRT_LEVEL, vehicle, 13f);
            return true;
        }

        private bool BuyTruck(Ped player)
        {
            var model = new Model("rebel");
            if (!model.IsValid || !model.Request(1500)) return false;
            var at = _front + new Vector3(0f, 0f, 0.5f) + player.ForwardVector * 5f;
            var vehicle = World.CreateVehicle(model, at, player.Heading);
            model.MarkAsNoLongerNeeded();
            if (vehicle == null || !vehicle.Exists()) return false;
            vehicle.IsPersistent = true;
            Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, vehicle, 95, 70, 50);
            Function.Call(Hash.SET_VEHICLE_DIRT_LEVEL, vehicle, 11f);
            Memory.MovedThings.Keep(vehicle);
            return true;
        }

        private static bool Firearm(Weapon weapon) => weapon.Hash != WeaponHash.Unarmed && weapon.MaxAmmoInClip > 0;

        private static bool Refill(Ped player)
        {
            var weapon = player.Weapons.Current;
            if (!Firearm(weapon)) return false;
            weapon.Ammo += weapon.MaxAmmoInClip * 2;
            return true;
        }

        private static bool Heal(Ped player, int points)
        {
            if (player.Health >= player.MaxHealth) return false;
            player.Health = Math.Min(player.MaxHealth, player.Health + points);
            player.ClearBloodDamage();
            return true;
        }

        private static bool Sell(Ped player, bool firearm)
        {
            var weapon = player.Weapons.Current;
            if (weapon.Hash == WeaponHash.Unarmed || Firearm(weapon) != firearm) return false;
            player.Weapons.Remove(weapon);
            return true;
        }
    }
}
