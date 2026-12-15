using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Menus;

namespace UltimoRefugio.Bag
{
    /// <summary>La mochila en pantalla: aceptar usa o se pone, izquierda tira.</summary>
    internal sealed class BagMenu
    {
        private const int Visible = 12;

        private readonly Backpack _backpack;
        private readonly ItemActions _actions;
        private readonly Panel _panel = new Panel();

        public BagMenu(Backpack backpack, ItemActions actions)
        {
            _backpack = backpack;
            _actions = actions;
        }

        public bool IsOpen { get; private set; }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            _panel.Reset();
        }

        public void Update(Ped player)
        {
            if (!IsOpen) return;
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            var items = _backpack.Items(player);
            var labels = items.Select(i => i.Label).ToList();
            if (labels.Count == 0) labels.Add("(vacía)");
            int side = _panel.Navigate(labels.Count);
            _panel.Clamp(labels.Count);
            int first = Math.Max(0, Math.Min(_panel.Selected - Visible / 2, labels.Count - Visible));
            _panel.Draw($"Mochila  {items.Count}/{Backpack.Capacity}", labels.Skip(first).Take(Visible).ToList(),
                new List<string> { "Aceptar: usar, empuñar o ponerse", "Izquierda: tirar uno    Cancelar: cerrar" },
                highlight: _panel.Selected - first);
            if (Panel.Cancelled) Toggle();
            else if (items.Count > 0 && Panel.Accepted) _actions.Use(items[_panel.Selected], player);
            else if (items.Count > 0 && side < 0) _actions.Drop(items[_panel.Selected], player);
        }
    }
}
