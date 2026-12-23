using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UltimoRefugio.Saves.Roster
{
    /// <summary>Texto de los personajes y vehículos guardados. Sin tipos del juego: se prueba fuera de él.</summary>
    internal static class Field
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public static string F(float value) => value.ToString("0.###", Invariant);

        public static float Float(string text) => float.TryParse(text, NumberStyles.Float, Invariant, out float v) ? v : 0f;

        public static int Int(string text) => int.TryParse(text, NumberStyles.Integer, Invariant, out int v) ? v : 0;
    }

    internal struct ActorRecord
    {
        public int Model, Health, MaxHealth, Armor, Car, Seat, Group, Accuracy;
        public uint Weapon;
        public float X, Y, Z, Heading;

        public string Write() => string.Join("/", Model.ToString(), Field.F(X), Field.F(Y), Field.F(Z), Field.F(Heading),
            Health.ToString(), MaxHealth.ToString(), Armor.ToString(), Weapon.ToString(), Car.ToString(), Seat.ToString(),
            Group.ToString(), Accuracy.ToString());

        public static ActorRecord? Read(string text)
        {
            var p = text.Split('/');
            if (p.Length != 13) return null;
            uint.TryParse(p[8], out uint weapon);
            return new ActorRecord
            {
                Model = Field.Int(p[0]), X = Field.Float(p[1]), Y = Field.Float(p[2]), Z = Field.Float(p[3]),
                Heading = Field.Float(p[4]), Health = Field.Int(p[5]), MaxHealth = Field.Int(p[6]), Armor = Field.Int(p[7]),
                Weapon = weapon, Car = Field.Int(p[9]), Seat = Field.Int(p[10]), Group = Field.Int(p[11]), Accuracy = Field.Int(p[12]),
            };
        }
    }

    internal struct VehicleRecord
    {
        public int Model;
        public float X, Y, Z, Heading, Engine, Body;

        public string Write() => string.Join("/", Model.ToString(), Field.F(X), Field.F(Y), Field.F(Z), Field.F(Heading),
            Field.F(Engine), Field.F(Body));

        public static VehicleRecord? Read(string text)
        {
            var p = text.Split('/');
            if (p.Length != 7) return null;
            return new VehicleRecord
            {
                Model = Field.Int(p[0]), X = Field.Float(p[1]), Y = Field.Float(p[2]), Z = Field.Float(p[3]),
                Heading = Field.Float(p[4]), Engine = Field.Float(p[5]), Body = Field.Float(p[6]),
            };
        }
    }

    /// <summary>Un grupo: cabecera libre, sus personajes y sus vehículos. Las líneas los separan con comas.</summary>
    internal sealed class GroupRecord
    {
        public GroupRecord(params string[] head) => Head = head;

        public string[] Head { get; }
        public List<ActorRecord> Actors { get; } = new List<ActorRecord>();
        public List<VehicleRecord> Vehicles { get; } = new List<VehicleRecord>();

        public string Write() => string.Join(";", Head) + "!" + string.Join("~", Actors.Select(a => a.Write()))
            + "!" + string.Join("~", Vehicles.Select(v => v.Write()));

        public static GroupRecord Read(string text)
        {
            var parts = text.Split('!');
            if (parts.Length != 3) return null;
            var group = new GroupRecord(parts[0].Split(';'));
            foreach (var entry in parts[1].Split('~'))
                if (ActorRecord.Read(entry) is ActorRecord actor) group.Actors.Add(actor);
            foreach (var entry in parts[2].Split('~'))
                if (VehicleRecord.Read(entry) is VehicleRecord vehicle) group.Vehicles.Add(vehicle);
            return group;
        }

        public static string Line(string key, IEnumerable<GroupRecord> groups) => key + "=" + string.Join(",", groups.Select(g => g.Write()));

        public static List<GroupRecord> List(IEnumerable<string> entries) => entries.Select(Read).Where(g => g != null).ToList();
    }
}
