using System;
using System.Linq;
using UltimoRefugio.Items;
using UltimoRefugio.Saves.Roster;

namespace UltimoRefugio.Events.Supply
{
    /// <summary>La caja de un suceso sin vaciar: dónde está, cuánto le queda y qué contiene. Sin tipos del juego.</summary>
    internal sealed class SupplyCrateRecord
    {
        public int Kind, SecondsLeft;
        public float X, Y, Z, Heading;
        public SlotInventory Box;

        public string Write() => string.Join(";", Kind.ToString(), Field.F(X), Field.F(Y), Field.F(Z), Field.F(Heading),
            SecondsLeft.ToString(), Box.Size.ToString(), Field.F(Box.MaxWeight), string.Join("~", ItemSerializer.WriteAll(Box)));

        public static SupplyCrateRecord Read(string text, int kinds)
        {
            var p = text.Split(';');
            if (p.Length != 9) return null;
            int kind = Field.Int(p[0]), size = Field.Int(p[6]);
            if (kind < 0 || kind >= kinds || size <= 0 || size > 64) return null;
            var box = new SlotInventory(size, Field.Float(p[7]));
            foreach (var entry in p[8].Split(new[] { '~' }, StringSplitOptions.RemoveEmptyEntries)
                         .Select(ItemSerializer.Read).Where(s => s != null))
                box.TryAdd(entry);
            return new SupplyCrateRecord
            {
                Kind = kind, X = Field.Float(p[1]), Y = Field.Float(p[2]), Z = Field.Float(p[3]), Heading = Field.Float(p[4]),
                SecondsLeft = Math.Max(0, Field.Int(p[5])), Box = box,
            };
        }
    }
}
