using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UltimoRefugio.Items
{
    /// <summary>Texto del guardado de un montón: <c>id:cantidad:carga:accesorios</c>.</summary>
    internal static class ItemSerializer
    {
        public static string Write(ItemStack s) =>
            string.Join(":", s.Def.Id, s.Count.ToString(CultureInfo.InvariantCulture),
                s.Charge.ToString(CultureInfo.InvariantCulture), s.Attachments);

        /// <summary>Nulo si el id ya no existe o los datos están rotos: un objeto retirado no rompe la carga.</summary>
        public static ItemStack Read(string text)
        {
            var p = text.Split(':');
            if (p.Length < 3 || !int.TryParse(p[1], out int count) || !int.TryParse(p[2], out int charge)) return null;
            var def = ItemCatalog.Get(p[0]);
            if (def == null || count <= 0) return null;
            return new ItemStack(def, System.Math.Min(count, def.MaxStack))
                { Charge = charge, Attachments = p.Length > 3 ? p[3] : "" };
        }

        public static IEnumerable<string> WriteAll(SlotInventory inventory) =>
            Enumerable.Range(0, inventory.Size).Where(i => inventory[i] != null).Select(i => Write(inventory[i]));
    }
}
