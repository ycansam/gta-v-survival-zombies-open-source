using System.Globalization;

namespace UltimoRefugio.Infected
{
    /// <summary>El cuerpo que tenía un infectado al guardar: para que vuelva igual.</summary>
    internal struct SleeperBody
    {
        public int Model, Health, MaxHealth;
        public float Heading;
        /// <summary>Qué hacía (<see cref="SleeperMood"/>), su sitio y a dónde iba.</summary>
        public SleeperMood Mood;
        public float HomeX, HomeY, HomeZ, GoalX, GoalY, GoalZ;
    }

    /// <summary>Agresividad y movimiento de un infectado al guardar.</summary>
    internal enum SleeperMood { Calm, Chasing, Searching, Returning }

    /// <summary>Texto de un apunte del censo. Los de partidas antiguas no traen cuerpo. Sin tipos del juego.</summary>
    internal struct SleeperRecord
    {
        private const int Short = 6, Full = 10, Moody = 17;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public float X, Y, Z;
        public int Kind;
        public bool Placed, Dormant;
        public SleeperBody? Body;
        /// <summary>Id propio; las partidas antiguas no lo traen.</summary>
        public string Id;

        public string Write()
        {
            string text = string.Format(Invariant, "{0:0.0};{1:0.0};{2:0.0};{3};{4};{5}", X, Y, Z, Kind, Placed ? 1 : 0, Dormant ? 1 : 0);
            if (Body is SleeperBody b)
                text += string.Format(Invariant, ";{0};{1:0};{2};{3};{4};{5:0.0};{6:0.0};{7:0.0};{8:0.0};{9:0.0};{10:0.0}",
                    b.Model, b.Heading, b.Health, b.MaxHealth, (int)b.Mood, b.HomeX, b.HomeY, b.HomeZ, b.GoalX, b.GoalY, b.GoalZ);
            return Id == null ? text : UltimoRefugio.Saves.PersistentId.Tag(text, Id);
        }

        public static SleeperRecord? Read(string entry)
        {
            int mark = entry.LastIndexOf('#');
            string id = mark < 0 ? null : entry.Substring(mark + 1);
            var f = (mark < 0 ? entry : entry.Substring(0, mark)).Split(';');
            if (f.Length != Short && f.Length != Full && f.Length != Moody
                || !Number(f[0], out float x) || !Number(f[1], out float y) || !Number(f[2], out float z)
                || !int.TryParse(f[3], out int kind)) return null;
            var record = new SleeperRecord { X = x, Y = y, Z = z, Kind = kind, Placed = f[4] == "1", Dormant = f[5] == "1", Id = id };
            if (f.Length >= Full && int.TryParse(f[6], out int model) && Number(f[7], out float heading)
                && int.TryParse(f[8], out int health) && int.TryParse(f[9], out int max))
            {
                var body = new SleeperBody { Model = model, Heading = heading, Health = health, MaxHealth = max };
                if (f.Length == Moody && int.TryParse(f[10], out int mood) && Number(f[11], out body.HomeX) && Number(f[12], out body.HomeY)
                    && Number(f[13], out body.HomeZ) && Number(f[14], out body.GoalX) && Number(f[15], out body.GoalY)
                    && Number(f[16], out body.GoalZ)) body.Mood = (SleeperMood)mood;
                record.Body = body;
            }
            return record;
        }

        private static bool Number(string text, out float value) => float.TryParse(text, NumberStyles.Float, Invariant, out value);
    }
}
