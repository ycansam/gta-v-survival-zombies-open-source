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

    /// <summary>Compraventa en los puestos del campamento; la moneda son los materiales.</summary>
    internal sealed class TradeMenu
    {
        private const float Reach = 3f;

        private sealed class Deal
        {
            public string Label;
            /// <summary>Materiales que cuesta; negativo si te pagan.</summary>
            public int Price;
            /// <summary>Entrega lo comprado o retira lo vendido; falso si no se puede.</summary>
            public Func<Ped, bool> Do;
        }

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
            var info = new List<string> { $"Materiales: {_inventory.Materials}", "Aceptar: cerrar trato    Cancelar: salir" };
            if (_left != null) info.Insert(1, $"Existencias del camión: {_left()}");
            _panel.Draw(_title ?? Title(_stall), rows, info);
            if (Panel.Cancelled || _valid != null && !_valid() || player.Position.DistanceTo2D(_front) > Reach || player.IsDead) Close();
            else if (Panel.Accepted) Strike(_deals[_panel.Selected], player);
        }

        private void Strike(Deal deal, Ped player)
        {
            if (deal.Price > _inventory.Materials)
                Notification.Show($"Faltan {deal.Price - _inventory.Materials} materiales.");
            else if (deal.Price > 0 && _left != null && _left() <= 0) Notification.Show("El camión se ha quedado sin existencias.");
            else if (!deal.Do(player)) Notification.Show("No puedes hacer ese trato ahora.");
            else
            {
                _inventory.Materials -= deal.Price;
                if (deal.Price > 0) _use?.Invoke();
                Notification.Show("Trato hecho.");
            }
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
                Buy("Agua de lluvia hervida", 1, p => i.Water += 1),
                Buy("Café de puchero (+1 comida, +1 agua)", 2, p => { i.Food++; i.Water++; }),
                new Deal { Label = "Licor casero (recupera algo de salud)", Price = 2, Do = p => Heal(p, 25) },
                Trade("Vender 2 de agua", -1, () => i.Water >= 2, () => i.Water -= 2),
            };
            if (stall == Stall.Verduras) return new List<Deal>
            {
                Buy("Fruta del día (1 ración)", 1, p => i.Food += 1),
                Buy("Cesta del huerto (3 raciones)", 2, p => i.Food += 3),
                Trade("Vender 3 raciones", -1, () => i.Food >= 3, () => i.Food -= 3),
            };
            if (stall == Stall.Farmacia) return new List<Deal>
            {
                Buy("Vendas (1 medicina)", 4, p => i.Medicine++),
                Buy("Botiquín (3 medicinas)", 10, p => i.Medicine += 3),
                new Deal { Label = "Cura completa", Price = 3, Do = p => Heal(p, p.MaxHealth) },
                Trade("Vender 1 medicina", -2, () => i.Medicine >= 1, () => i.Medicine--),
            };
            if (stall == Stall.Chatarra) return new List<Deal>
            {
                torch,
                Buy("Bidón de gasolina", 3, p => i.Fuel++),
                new Deal { Label = "Chapas de blindaje (chaleco)", Price = 6, Do = p => { if (p.Armor >= 50) return false; p.Armor = 50; return true; } },
                Trade("Vender 1 bidón", -1, () => i.Fuel >= 1, () => i.Fuel--),
                new Deal { Label = "Vender el arma blanca en la mano", Price = -1, Do = p => Sell(p, false) },
            };
            if (stall == Stall.Armas) return new List<Deal>
            {
                torch,
                Buy("Pistola y 36 balas", 8, p => p.Weapons.Give(WeaponHash.Pistol, 36, false, true)),
                Buy("Escopeta y 16 cartuchos", 14, p => p.Weapons.Give(WeaponHash.PumpShotgun, 16, false, true)),
                Buy("Machete", 2, p => p.Weapons.Give(WeaponHash.Machete, 1, false, true)),
                new Deal { Label = "Munición para el arma en la mano", Price = 3, Do = Refill },
                new Deal { Label = "Vender el arma de fuego en la mano", Price = -5, Do = p => Sell(p, true) },
                new Deal { Label = "Vender el arma blanca en la mano", Price = -1, Do = p => Sell(p, false) },
            };
            if (stall == Stall.Comida) return new List<Deal>
            {
                Buy("2 raciones", 2, p => i.Food += 2),
                Buy("2 de agua", 2, p => i.Water += 2),
                Trade("Vender 2 raciones", -1, () => i.Food >= 2, () => i.Food -= 2),
                Trade("Vender 2 de agua", -1, () => i.Water >= 2, () => i.Water -= 2),
            };
            return new List<Deal>
            {
                torch,
                Buy("1 medicina", 4, p => i.Medicine++),
                Buy("1 bidón de gasolina", 3, p => i.Fuel++),
                Trade("Vender 1 medicina", -2, () => i.Medicine >= 1, () => i.Medicine--),
                Trade("Vender 1 bidón", -1, () => i.Fuel >= 1, () => i.Fuel--),
            };
        }

        private static Deal Buy(string label, int price, Action<Ped> give) =>
            new Deal { Label = label, Price = price, Do = p => { give(p); return true; } };

        private static Deal Trade(string label, int price, Func<bool> has, Action take) =>
            new Deal { Label = label, Price = price, Do = p => { if (!has()) return false; take(); return true; } };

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
