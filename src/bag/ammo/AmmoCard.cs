using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Weapons;

namespace UltimoRefugio.Bag
{
    internal enum AmmoLineKind { Title, Row, Note }

    internal struct AmmoLine
    {
        public AmmoLineKind Kind;
        public string Text, Value;
    }

    /// <summary>Lo que dice la ficha sobre la munición del arma o del montón elegido (solo texto).</summary>
    internal static class AmmoCard
    {
        private const int MaxNames = 3;

        /// <summary>Nulo si el objeto no es un arma de fuego ni munición.</summary>
        /// <param name="chars">Letras que caben en una línea.</param>
        public static List<AmmoLine> For(AmmoBook book, BagItem item, int chars)
        {
            var gun = book.Gun(item);
            if (gun != null) return ForGun(book, gun, chars);
            var stock = book.Stock(item);
            return stock == null ? null : ForStock(book, stock, chars);
        }

        /// <summary>Resumen de una línea para «Inspeccionar»; nulo si no es un arma de fuego.</summary>
        public static string Summary(AmmoBook book, BagItem item)
        {
            var gun = book.Gun(item);
            if (gun == null || !UsesRounds(gun.Group)) return null;
            var family = AmmoTable.OfGroup(gun.Group);
            string loaded = $"{gun.Rounds} balas en el arma";
            return family == null ? loaded : $"{loaded}, {book.Reserve(family)} de reserva";
        }

        private static bool UsesRounds(uint group) =>
            AmmoTable.OfGroup(group) != null || group == WeaponSlots.HeavyGroup || group == WeaponSlots.StunGroup;

        private static List<AmmoLine> ForGun(AmmoBook book, AmmoGun gun, int chars)
        {
            if (!UsesRounds(gun.Group)) return null;
            var family = AmmoTable.OfGroup(gun.Group);
            var lines = new List<AmmoLine> { Title(family == null ? "Munición" : family.Name), Row("En el arma", $"{gun.Rounds} balas") };
            if (family == null) { Note(lines, "No hay munición de repuesto para esta arma.", chars); return lines; }
            lines.Add(Row("Reserva en mochila", $"{book.Reserve(family)} balas"));
            Breakdown(lines, book, family, family.LooseId, "Sueltas", chars);
            if (family.MagId != null) Breakdown(lines, book, family, family.MagId, "Cargadores", chars);
            var others = book.GunsOf(family).Where(g => g != gun).Select(g => g.Name).ToList();
            if (others.Count > 0)
                Note(lines, "Reserva compartida con: " + others[0] + (others.Count > 1 ? $" y {others.Count - 1} más" : ""), chars);
            if (!gun.Carried) Note(lines, "Equípala para poder cargarla.", chars);
            return lines;
        }

        private static List<AmmoLine> ForStock(AmmoBook book, AmmoStock stock, int chars)
        {
            var family = AmmoTable.OfItem(stock.ItemId);
            var lines = new List<AmmoLine>
            {
                Title(family.Name),
                Row("En este montón", $"{stock.Rounds} balas ({stock.Count} x {AmmoTable.RoundsPerUnit(stock.ItemId)})"),
                Row("Total en mochila", $"{book.Reserve(family)} balas"),
            };
            var guns = book.GunsOf(family).ToList();
            if (guns.Count == 0) { Note(lines, "Ninguna de tus armas la usa.", chars); return lines; }
            Note(lines, "Sirve para:", chars);
            foreach (var gun in guns.Take(MaxNames)) Note(lines, "· " + gun.Name + (gun.Carried ? " (puesta)" : " (guardada)"), chars);
            if (guns.Count > MaxNames) Note(lines, $"y {guns.Count - MaxNames} más", chars);
            return lines;
        }

        private static void Breakdown(List<AmmoLine> lines, AmmoBook book, AmmoFamily family, string itemId, string label, int chars)
        {
            int units = book.StockOf(family).Where(s => s.ItemId == itemId).Sum(s => s.Count);
            int each = AmmoTable.RoundsPerUnit(itemId);
            if (units > 0) Note(lines, $"{label}: {units * each} ({units} x {each})", chars);
        }

        private static AmmoLine Title(string text) => new AmmoLine { Kind = AmmoLineKind.Title, Text = text.ToUpperInvariant() };

        private static AmmoLine Row(string label, string value) => new AmmoLine { Kind = AmmoLineKind.Row, Text = label, Value = value };

        private static void Note(List<AmmoLine> lines, string text, int chars)
        {
            string line = "";
            foreach (var word in text.Split(' '))
            {
                if (line.Length > 0 && line.Length + 1 + word.Length > chars) { lines.Add(new AmmoLine { Kind = AmmoLineKind.Note, Text = line }); line = ""; }
                line += (line.Length == 0 ? "" : " ") + word;
            }
            lines.Add(new AmmoLine { Kind = AmmoLineKind.Note, Text = line });
        }
    }
}
