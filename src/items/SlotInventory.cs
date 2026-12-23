using System;
using System.Linq;

namespace UltimoRefugio.Items
{
    /// <summary>Rejilla de huecos con peso máximo. Lógica pura: apilar, dividir, mover y quitar.</summary>
    internal sealed class SlotInventory
    {
        private readonly ItemStack[] _slots;

        public SlotInventory(int slots, float maxWeight)
        {
            _slots = new ItemStack[slots];
            MaxWeight = maxWeight;
        }

        public int Size => _slots.Length;
        public float MaxWeight { get; set; }
        public float Weight => _slots.Where(s => s != null).Sum(s => s.TotalWeight);
        public ItemStack this[int index] => _slots[index];

        /// <summary>Si el montón entero cabría ahora, sin meterlo.</summary>
        public bool CanAdd(ItemStack stack) =>
            stack != null && stack.Count > 0 && Weight + stack.TotalWeight <= MaxWeight + 1e-4f && Fits(stack);

        /// <summary>Mete todo el montón o nada; falso si no cabe por huecos o por peso. Rellena montones y luego huecos vacíos.</summary>
        public bool TryAdd(ItemStack stack)
        {
            if (stack == null || stack.Count <= 0) return false;
            if (Weight + stack.TotalWeight > MaxWeight + 1e-4f || !Fits(stack)) return false;
            int left = stack.Count;
            for (int i = 0; i < _slots.Length && left > 0; i++)
            {
                var slot = _slots[i];
                if (slot == null || !slot.CanMerge(stack)) continue;
                int moved = Math.Min(left, slot.Def.MaxStack - slot.Count);
                slot.Count += moved;
                left -= moved;
            }
            for (int i = 0; i < _slots.Length && left > 0; i++)
            {
                if (_slots[i] != null) continue;
                int moved = Math.Min(left, stack.Def.MaxStack);
                _slots[i] = stack.With(moved);
                left -= moved;
            }
            return true;
        }

        /// <summary>Quita hasta <paramref name="count"/> unidades del hueco y las devuelve; nulo si está vacío.</summary>
        public ItemStack Take(int index, int count)
        {
            var slot = _slots[index];
            if (slot == null || count <= 0) return null;
            int taken = Math.Min(count, slot.Count);
            var result = slot.With(taken);
            slot.Count -= taken;
            if (slot.Count == 0) _slots[index] = null;
            return result;
        }

        /// <summary>Quita exactamente <paramref name="count"/> unidades del tipo; falso (sin quitar nada) si no hay tantas.</summary>
        public bool Remove(string id, int count)
        {
            if (count <= 0) return true;
            if (Count(id) < count) return false;
            for (int i = 0; i < _slots.Length && count > 0; i++)
                if (_slots[i] != null && _slots[i].Def.Id == id) count -= Take(i, count).Count;
            return true;
        }

        /// <summary>Saca una unidad del tipo, la mejor conservada; nulo si ninguna llega al mínimo.</summary>
        public ItemStack TakeBest(string id, int minCondition)
        {
            int best = -1;
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i] != null && _slots[i].Def.Id == id && _slots[i].Condition >= minCondition
                    && (best < 0 || _slots[i].Condition > _slots[best].Condition)) best = i;
            return best < 0 ? null : Take(best, 1);
        }

        /// <summary>Parte un hueco: la mitad (redondeada hacia abajo) va a un hueco vacío. Falso si no se puede.</summary>
        public bool Split(int index)
        {
            var slot = _slots[index];
            int target = Array.IndexOf(_slots, null);
            if (slot == null || slot.Count < 2 || target < 0) return false;
            _slots[target] = Take(index, slot.Count / 2);
            return true;
        }

        /// <summary>Mueve o intercambia dos huecos; si son del mismo tipo los funde.</summary>
        public void Move(int from, int to)
        {
            if (from == to) return;
            var a = _slots[from];
            var b = _slots[to];
            if (a != null && b != null && b.CanMerge(a))
            {
                int moved = Math.Min(a.Count, b.Def.MaxStack - b.Count);
                b.Count += moved;
                a.Count -= moved;
                if (a.Count == 0) _slots[from] = null;
                return;
            }
            _slots[from] = b;
            _slots[to] = a;
        }

        /// <summary>Agrupa por categoría y nombre, junta montones y deja los huecos vacíos al final.</summary>
        public void Sort()
        {
            var items = _slots.Where(s => s != null)
                .OrderBy(s => s.Def.Category).ThenBy(s => s.Def.Name).ToList();
            Array.Clear(_slots, 0, _slots.Length);
            foreach (var item in items) TryAddIgnoringWeight(item);
        }

        /// <summary>Copia de los huecos, para deshacer un cambio a medias.</summary>
        public ItemStack[] Snapshot() => _slots.Select(s => s?.With(s.Count)).ToArray();

        public void Restore(ItemStack[] snapshot) => Array.Copy(snapshot, _slots, _slots.Length);

        public void Clear() => Array.Clear(_slots, 0, _slots.Length);

        public int Count(string id) => _slots.Where(s => s != null && s.Def.Id == id).Sum(s => s.Count);

        private bool Fits(ItemStack stack)
        {
            int room = _slots.Count(s => s == null) * stack.Def.MaxStack
                + _slots.Where(s => s != null && s.CanMerge(stack)).Sum(s => s.Def.MaxStack - s.Count);
            return room >= stack.Count;
        }

        private void TryAddIgnoringWeight(ItemStack stack)
        {
            float saved = MaxWeight;
            MaxWeight = float.MaxValue;
            TryAdd(stack);
            MaxWeight = saved;
        }
    }
}
