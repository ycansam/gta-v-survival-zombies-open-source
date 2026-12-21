using GTA;
using GTA.Native;

namespace UltimoRefugio.Bag
{
    /// <summary>Quitarse una prenda o accesorio del maniquí: pasa al ropero de la mochila y el hueco queda sin prenda.</summary>
    internal sealed class Unequip
    {
        private readonly Closet _closet;
        private readonly Backpack _backpack;

        public Unequip(Closet closet, Backpack backpack)
        {
            _closet = closet;
            _backpack = backpack;
        }

        /// <summary>Motivo por el que no se puede quitar ahora; nulo si se puede.</summary>
        public string Block(EquipSlot slot, Ped player)
        {
            if (!slot.IsGarment || slot.Worn == null) return "No llevas nada ahí.";
            return _backpack.Free(player) <= 0 ? "Mochila llena." : null;
        }

        public bool Remove(EquipSlot slot, Ped player)
        {
            if (Block(slot, player) != null) return false;
            var current = new Garment { Slot = slot.PedSlot, Prop = slot.Prop }.Current(player); // antes de limpiar
            if (current == null) return false;
            _closet.Add(current);
            var bare = NakedLook.Bare(player, slot.Prop, slot.PedSlot);
            bare.Wear(player);
            _closet.Unwear(player, bare);
            return true;
        }

        /// <summary>Prendas guardadas del mismo hueco: posición en el ropero y nombre.</summary>
        public System.Collections.Generic.List<(int Index, string Label)> Alternatives(EquipSlot slot, Ped player)
        {
            var list = new System.Collections.Generic.List<(int, string)>();
            for (int i = 0; i < _closet.Stored.Count; i++)
            {
                var g = _closet.Stored[i];
                if (g.Prop == slot.Prop && g.Slot == slot.PedSlot && g.Fits(player)) list.Add((i, g.Label));
            }
            return list;
        }

        public bool Swap(int index, Ped player) => _closet.Wear(index, player);
    }
}
