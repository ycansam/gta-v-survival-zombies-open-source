using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UltimoRefugio.Campaign
{
    /// <summary>La línea <c>campana_paso=</c> de la partida: el paso en curso y cómo estaba.</summary>
    internal static class ResumeMarkText
    {
        public const string Key = "campana_paso";

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public static string Line(ResumeMark mark) => Key + "=" + string.Join("|",
            string.Join(";", mark.Mission, mark.Step, mark.Done, Write(mark.Player)),
            string.Join("^", mark.Vehicles.Select(v => string.Join(";", v.Id, v.Model, Write(v.At)))),
            string.Join("^", mark.Hostiles.Select(h => string.Join(";", h.Id, h.Guards ? 1 : 0, h.Count, Write(h.Radius), Write(h.At)))));

        /// <summary>Nulo si falta o está dañada: se sigue desde el punto de control.</summary>
        public static ResumeMark Parse(string text)
        {
            var parts = text?.Split('|');
            if (parts == null || parts.Length != 3) return null;
            try
            {
                var head = parts[0].Split(';');
                var mark = new ResumeMark
                {
                    Mission = Int(head[0]), Step = Int(head[1]), Done = Int(head[2]), Player = Read(head, 3),
                };
                foreach (var f in Items(parts[1]))
                    mark.Vehicles.Add(new VehicleMark { Id = f[0], Model = f[1], At = Read(f, 2) });
                foreach (var f in Items(parts[2]))
                    mark.Hostiles.Add(new HostileMark { Id = f[0], Guards = f[1] == "1", Count = Int(f[2]), Radius = Float(f[3]), At = Read(f, 4) });
                return mark;
            }
            catch (System.FormatException) { return null; }
            catch (System.OverflowException) { return null; }
            catch (System.IndexOutOfRangeException) { return null; }
        }

        private static IEnumerable<string[]> Items(string text) =>
            text.Split(new[] { '^' }, System.StringSplitOptions.RemoveEmptyEntries).Select(i => i.Split(';'));

        private static string Write(float value) => value.ToString(Invariant);

        private static string Write(Spot at) => string.Join(";", Write(at.X), Write(at.Y), Write(at.Z), Write(at.Heading));

        private static int Int(string text) => int.Parse(text, Invariant);

        private static float Float(string text) => float.Parse(text, NumberStyles.Float, Invariant);

        private static Spot Read(string[] fields, int from) =>
            new Spot(Float(fields[from]), Float(fields[from + 1]), Float(fields[from + 2]), Float(fields[from + 3]));
    }
}
