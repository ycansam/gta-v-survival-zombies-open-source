using UltimoRefugio.Items;

namespace UltimoRefugio.Bag
{
    /// <summary>Cuánta munición pasa de la mochila a un arma que se está quedando vacía, sin motor de juego.</summary>
    internal static class AmmoFeed
    {
        private const int Clips = 2;

        /// <summary>Saca de la mochila lo necesario y devuelve las balas que gana el arma.</summary>
        /// <param name="have">Balas que tiene el arma ahora.</param>
        /// <param name="clip">Lo que cabe en un cargador; se rellena cuando queda menos de uno, hasta dos.</param>
        public static int Take(SlotInventory bag, AmmoFamily family, int have, int clip)
        {
            if (clip <= 0 || have >= clip) return 0;
            int added = 0, target = clip * Clips;
            // Primero las sueltas; los cargadores quedan para cuando no haya.
            foreach (var id in new[] { family.LooseId, family.MagId })
                for (int i = 0; id != null && i < bag.Size && have + added < target; i++)
                {
                    var stack = bag[i];
                    if (stack == null || stack.Def.Id != id) continue;
                    int each = AmmoTable.RoundsPerUnit(id);
                    int units = System.Math.Min(stack.Count, (target - have - added + each - 1) / each);
                    added += bag.Take(i, units).Count * each;
                }
            return added;
        }
    }
}
