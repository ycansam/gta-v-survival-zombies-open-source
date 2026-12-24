using GTA;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Bag
{
    /// <summary>Mochila puesta: cuánto añade a la rejilla y su modelo en la espalda.</summary>
    internal sealed class BackpackGear
    {
        private readonly Inventory _inventory;
        private readonly BackpackMount _mount;

        public BackpackGear(Inventory inventory, BackpackMount mount)
        {
            _inventory = inventory;
            _mount = mount;
        }

        public ItemDef Worn { get; private set; }

        public string SaveLine => "pack=" + (Worn?.Id ?? "");

        public void Restore(string id, Ped player)
        {
            var def = ItemCatalog.Get(id ?? "");
            if (def == null || !BackpackTypes.Is(def.Id)) return;
            Worn = def;
            _mount.Show(player, def.Id);
        }

        /// <summary>Se pone la mochila del hueco. Si ya llevaba otra, se cambia (vuelve a la rejilla).</summary>
        public bool Equip(int slot, Ped player)
        {
            var stack = _inventory.Slots[slot];
            if (stack == null || !BackpackTypes.Is(stack.Def.Id)) return false;
            var previous = Worn;
            var next = BackpackTypes.All[stack.Def.Id];
            if (!BackpackSwap.Fits(_inventory.Slots, slot, previous,
                    Inventory.BaseSlots + next.Slots, Inventory.BaseWeight + next.Weight)) return false;
            // La nueva sale de su hueco antes de cambiar la rejilla: al encoger, ese hueco deja de existir.
            _inventory.Slots.Take(slot, 1);
            Worn = stack.Def;
            Resize();
            _mount.Show(player, Worn.Id);
            if (previous != null) _inventory.Slots.TryAdd(new ItemStack(previous));
            return true;
        }

        /// <summary>La mochila vuelve a la rejilla. Falla si lo que llevas ya no cabría sin ella.</summary>
        public bool Remove(Ped player)
        {
            if (Worn == null) return true;
            if (!CanRemove()) return false;
            var def = Worn;
            Worn = null;
            _inventory.Resize(Inventory.BaseSlots, Inventory.BaseWeight);
            _mount.Hide();
            _inventory.Slots.TryAdd(new ItemStack(def));
            return true;
        }

        public bool CanRemove() => Worn == null
            || (UsedSlots() <= Inventory.BaseSlots - 1 && _inventory.Slots.Weight + Worn.Weight <= Inventory.BaseWeight);

        public void Clear() => _mount.Hide();

        public void Update(Ped player)
        {
            if (Worn != null) _mount.Keep(player, Worn.Id);
        }

        private int UsedSlots()
        {
            int used = 0;
            for (int i = 0; i < _inventory.Slots.Size; i++) if (_inventory.Slots[i] != null) used++;
            return used;
        }

        private void Resize()
        {
            var t = BackpackTypes.All[Worn.Id];
            int slots = t.Slots; float weight = t.Weight;
            _inventory.Resize(Inventory.BaseSlots + slots, Inventory.BaseWeight + weight);
        }
    }
}
