using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Bag
{
    /// <summary>Mochila puesta: cuánto añade a la rejilla y su modelo en la espalda.</summary>
    internal sealed class BackpackGear
    {
        private static readonly string[] Models = { "prop_michael_backpack", "p_ld_heist_bag_01", "prop_cs_shopping_bag" };

        private readonly Inventory _inventory;
        private Prop _prop;

        public BackpackGear(Inventory inventory) => _inventory = inventory;

        public ItemDef Worn { get; private set; }

        public string SaveLine => "pack=" + (Worn?.Id ?? "");

        public void Restore(string id, Ped player)
        {
            var def = ItemCatalog.Get(id ?? "");
            if (def == null || !BackpackTypes.Is(def.Id)) return;
            Worn = def;
            Show(player);
        }

        /// <summary>Se pone la mochila del hueco. Si ya llevaba otra, se cambia (vuelve a la rejilla).</summary>
        public bool Equip(int slot, Ped player)
        {
            var stack = _inventory.Slots[slot];
            if (stack == null || !BackpackTypes.Is(stack.Def.Id)) return false;
            var previous = Worn;
            if (previous != null && !Remove(player)) return false;
            _inventory.Slots.Take(slot, 1);
            Worn = stack.Def;
            Resize();
            Show(player);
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
            Hide();
            _inventory.Slots.TryAdd(new ItemStack(def));
            return true;
        }

        public bool CanRemove() => Worn == null
            || (UsedSlots() <= Inventory.BaseSlots - 1 && _inventory.Slots.Weight + Worn.Weight <= Inventory.BaseWeight);

        public void Clear() => Hide();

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

        private void Show(Ped player)
        {
            Hide();
            foreach (var name in Models)
            {
                var model = new Model(name);
                if (!model.IsValid || !model.Request(300)) continue;
                var prop = World.CreateProp(model, player.Position, false, false);
                model.MarkAsNoLongerNeeded();
                if (prop == null) continue;
                int bone = Function.Call<int>(Hash.GET_PED_BONE_INDEX, player, 24816); // columna
                Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, prop, player, bone, 0.0f, -0.12f, 0.0f, 0f, 90f, 180f,
                    false, false, false, false, 2, true);
                _prop = prop;
                return;
            }
        }

        private void Hide()
        {
            if (_prop != null && _prop.Exists()) _prop.Delete();
            _prop = null;
        }
    }
}
