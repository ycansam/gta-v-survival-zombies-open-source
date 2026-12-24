using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UltimoRefugio.Items
{
    /// <summary>Texto del guardado de un montón: <c>id:cantidad:carga:accesorios[:estado]</c>.</summary>
    internal static class ItemSerializer
    {
        public static string Write(ItemStack s)
        {
            string text = string.Join(":", s.Def.Id, s.Count.ToString(CultureInfo.InvariantCulture),
                s.Charge.ToString(CultureInfo.InvariantCulture), s.Attachments);
            return s.Condition == ItemCondition.Best ? text : text + ":" + s.Condition.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Nulo si el id ya no existe o los datos están rotos: un objeto retirado no rompe la carga.</summary>
        public static ItemStack Read(string text)
        {
            var p = text.Split(':');
            if (p.Length < 3 || !int.TryParse(p[1], out int count) || !int.TryParse(p[2], out int charge)) return null;
            var def = ItemCatalog.Get(p[0]);
            if (def == null || count <= 0) return null;
            // El estado solo cuenta en lo que lo lleva: un arma guardada desgastada vuelve como nueva.
            int condition = ItemCondition.Tracks(def) && p.Length > 4 && int.TryParse(p[4], out int read)
                ? System.Math.Max(1, System.Math.Min(read, ItemCondition.Best)) : ItemCondition.Best;
            return new ItemStack(def, System.Math.Min(count, def.MaxStack))
                { Charge = charge, Attachments = p.Length > 3 ? p[3] : "", Condition = condition };
        }

        public static IEnumerable<string> WriteAll(SlotInventory inventory) =>
            Enumerable.Range(0, inventory.Size).Where(i => inventory[i] != null).Select(i => Write(inventory[i]));
    }
}
