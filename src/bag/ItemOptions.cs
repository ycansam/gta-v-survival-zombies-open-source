using System.Collections.Generic;
using GTA;
using GTA.Native;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Bag
{
    /// <summary>Único sitio que decide qué opciones salen en el desplegable de cada objeto y cuáles están atenuadas.</summary>
    internal sealed class ItemOptions
    {
        private readonly Needs _needs;
        private readonly BackpackGear _gear;
        private readonly Backpack _backpack;
        private readonly Unequip _unequip;

        public ItemOptions(Needs needs, BackpackGear gear, Backpack backpack, Unequip unequip)
        {
            _needs = needs;
            _gear = gear;
            _backpack = backpack;
            _unequip = unequip;
        }

        public List<DropdownOption> For(OptionTarget target, Ped player)
        {
            var list = new List<DropdownOption>();
            if (target.Equip != null) ForEquipment(target.Equip, player, list);
            else if (target.Item is BagItem item) ForItem(item, target.GridSlot, player, list);
            return list;
        }

        private void ForEquipment(EquipSlot slot, Ped player, List<DropdownOption> list)
        {
            if (slot.IsGarment)
            {
                if (slot.Worn == null) return;
                list.Add(O("unequip", "Quitar", null, _unequip.Block(slot, player)));
                list.Add(O("swap", "Cambiar por otra", null, _unequip.Alternatives(slot, player).Count == 0 ? "No tienes otra prenda de este hueco." : null));
                list.Add(Inspect());
                return;
            }
            if (!(slot.Item is BagItem item)) return;
            if (item.Kind == BagKind.Pack)
            {
                list.Add(O("use", "Quitar", InputGlyphs.Accept, _gear.CanRemove() ? null : "Vacía antes la mochila: no cabría lo que llevas."));
                list.Add(Inspect());
                return;
            }
            bool inHand = Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player) == unchecked((uint)item.Key);
            list.Add(O("use", "Equipar", InputGlyphs.Accept, inHand ? "Ya la llevas en la mano." : null));
            list.Add(O("holster", "Guardar", null, inHand ? null : "No la llevas en la mano."));
            list.Add(O("drop", "Soltar el arma", InputGlyphs.Drop));
            list.Add(Inspect());
        }

        private void ForItem(BagItem item, int gridSlot, Ped player, List<DropdownOption> list)
        {
            switch (item.Kind)
            {
                case BagKind.Clothing:
                    list.Add(O("use", "Ponerte", InputGlyphs.Accept));
                    list.Add(O("drop", "Tirar", InputGlyphs.Drop));
                    break;
                case BagKind.Accessory:
                    list.Add(O("use", "Quitar", InputGlyphs.Accept));
                    break;
                case BagKind.Pack:
                    list.Add(O("use", "Quitar", InputGlyphs.Accept, _gear.CanRemove() ? null : "Vacía antes la mochila: no cabría lo que llevas."));
                    break;
                case BagKind.Stack:
                    ForStack(item, gridSlot, player, list);
                    return;
                default:
                    return;
            }
            list.Add(Inspect());
        }

        private void ForStack(BagItem item, int gridSlot, Ped player, List<DropdownOption> list)
        {
            switch (item.Category)
            {
                case ItemCategory.Food: list.Add(O("use", "Consumir", InputGlyphs.Accept, _needs.Food >= 95f ? "No tienes hambre." : null)); break;
                case ItemCategory.Drink: list.Add(O("use", "Beber", InputGlyphs.Accept, _needs.Water >= 95f ? "No tienes sed." : null)); break;
                case ItemCategory.Medicine: list.Add(O("use", "Usar (curar)", InputGlyphs.Accept, player.Health >= player.MaxHealth ? "Ya estás sano." : null)); break;
                case ItemCategory.Ammo: list.Add(O("use", "Cargar arma", InputGlyphs.Accept, AmmoBlock(gridSlot, player))); break;
                case ItemCategory.Attachment: list.Add(O("use", "Montar", InputGlyphs.Accept, AttachBlock(item, player))); break;
                case ItemCategory.Weapon: list.Add(O("use", "Equipar", InputGlyphs.Accept)); break;
                case ItemCategory.Backpack: list.Add(O("use", "Equipar", InputGlyphs.Accept)); break;
            }
            bool many = item.Count > 1;
            if (item.Category != ItemCategory.Backpack && item.Category != ItemCategory.Attachment)
                list.Add(O("split", "Dividir", InputGlyphs.Split, !many ? "Solo hay una unidad." : !HasFreeSlot() ? "No hay hueco libre." : null));
            list.Add(O("move", "Mover / intercambiar", InputGlyphs.Move));
            list.Add(O("drop", many ? "Tirar uno" : "Tirar", InputGlyphs.Drop));
            if (many) list.Add(O("dropall", "Tirar todo"));
            list.Add(Inspect());
        }

        private bool HasFreeSlot()
        {
            for (int i = 0; i < _backpack.Slots.Size; i++) if (_backpack.Slots[i] == null) return true;
            return false;
        }

        private string AmmoBlock(int gridSlot, Ped player)
        {
            var stack = _backpack.Slots[gridSlot];
            return stack != null && AmmoLoad.WeaponFor(stack.Def.Id, player) != 0 ? null : "No llevas un arma que use esa munición.";
        }

        private static string AttachBlock(BagItem item, Ped player)
        {
            uint weapon = Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player);
            uint component = UltimoRefugio.Weapons.Attachments.ComponentFor(item.Icon, weapon);
            if (weapon == 0 || component == 0) return "El arma de la mano no lo admite.";
            return Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON_COMPONENT, player, weapon, component) ? "Ya lo lleva puesto." : null;
        }

        private static DropdownOption Inspect() => O("inspect", "Inspeccionar");

        private static DropdownOption O(string id, string text, string shortcut = null, string reason = null) =>
            new DropdownOption { Id = id, Text = text, Shortcut = shortcut, Reason = reason };
    }
}
