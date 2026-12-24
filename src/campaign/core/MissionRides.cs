using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UltimoRefugio.Campaign
{
    internal enum RideChoice { Use, Wait, Create }

    /// <summary>
    /// Los vehículos de misión son únicos: su id estable en los coches recordados, cuáles se conservan y la limpieza de
    /// las copias que dejaron las partidas antiguas. Sin motor de juego, para poder comprobarlo.
    /// </summary>
    internal static class MissionRides
    {
        /// <summary>Línea de la partida que indica que la limpieza de copias ya está hecha.</summary>
        public const string CleanedKey = "campana_coches";

        private const string Prefix = "mision-";
        private const float CopyReach = 150f;

        /// <summary>Un vehículo que el jugador usa de una misión a otra.</summary>
        internal sealed class Keeper
        {
            public string Cast, Model, Name;
            public Spot[] Spawns;
        }

        public static readonly Keeper[] Kept =
        {
            new Keeper { Cast = "furgo", Model = "sandking", Name = "Camioneta de la misión", Spawns = new[] { Places.RescueCar, Places.RefugeCar } },
            new Keeper { Cast = "fuga", Model = "granger", Name = "Coche de la misión", Spawns = new[] { Places.LabCar, Places.RefugeCar } },
        };

        public static string Id(string cast) => Prefix + cast;

        public static Keeper Of(string cast) => Kept.FirstOrDefault(k => k.Cast == cast);

        /// <summary>Qué hacer con un vehículo del reparto que no está en escena: usar el que hay, esperarlo o crearlo.</summary>
        public static RideChoice Choose(bool kept, bool live, bool destroyed, bool remembered)
        {
            if (destroyed) return RideChoice.Create;
            if (live) return RideChoice.Use;
            // Recordado lejos: lo repone la memoria de coches donde quedó; crear otro lo duplicaría.
            return kept && remembered ? RideChoice.Wait : RideChoice.Create;
        }

        /// <summary>El vehículo de la misión que corresponde a la línea <c>vehicle=</c> guardada; -1 si es otro coche.</summary>
        public static int RideIndex(string ride, IReadOnlyList<VehicleMark> vehicles, Func<string, int> hash)
        {
            var parts = ride.Split(':');
            string id = parts.Length > 3 ? parts[3] : "";
            for (int i = 0; i < vehicles.Count; i++)
                // Con id manda el id: un coche propio del mismo modelo no es el de la misión.
                if (id.Length > 0 ? id == Id(vehicles[i].Id) : parts[0] == hash(vehicles[i].Model).ToString(CultureInfo.InvariantCulture))
                    return i;
            return -1;
        }

        /// <summary>
        /// Una sola vez por partida: el coche recordado que era el de la misión recibe su id estable y se olvidan sus copias
        /// vacías junto a los sitios donde la campaña lo creaba. El personal conserva su marca y los mejorados o con carga no se tocan.
        /// </summary>
        public static void Adopt(Dictionary<string, string> data, Func<string, int> hash)
        {
            if (data.ContainsKey(CleanedKey)) return;
            data[CleanedKey] = "1";
            if (!data.TryGetValue("campana", out var campaign) || campaign.StartsWith("0;") || !data.ContainsKey("cars")) return;
            foreach (var keeper in Kept) Adopt(data, keeper, hash(keeper.Model).ToString(CultureInfo.InvariantCulture));
        }

        private static void Adopt(Dictionary<string, string> data, Keeper keeper, string model)
        {
            var cars = data["cars"].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(c => c.Split('|')).ToList();
            var same = cars.Where(c => c.Length > 2 && c[1] == model).ToList();
            string id = Id(keeper.Cast);
            if (same.Count == 0 || same.Any(c => c[0] == id)) return;
            string personal = Value(data, "mycar"), riding = Value(data, "incar");
            var near = same.Where(c => Distance(c, keeper) <= CopyReach).OrderBy(c => Distance(c, keeper)).ToList();
            var chosen = same.FirstOrDefault(c => c[0] == personal) ?? same.FirstOrDefault(c => c[0] == riding) ?? near.FirstOrDefault();
            if (chosen == null) return;
            foreach (var copy in near.Where(c => c != chosen && c[0] != personal && c[0] != riding && !Owned(data, c[0])))
            {
                cars.Remove(copy);
                foreach (var key in Stashes(data, copy[0])) data.Remove(key);
            }
            Rename(data, chosen[0], id);
            chosen[0] = id;
            data["cars"] = string.Join(",", cars.Select(c => string.Join("|", c)));
        }

        private static string Value(Dictionary<string, string> data, string key) => data.TryGetValue(key, out var text) ? text : "";

        private static List<string> Stashes(Dictionary<string, string> data, string id) =>
            data.Keys.Where(k => k.StartsWith("stash:" + id + ":", StringComparison.Ordinal)).ToList();

        // Con mejoras pagadas o algo dentro, es del jugador.
        private static bool Owned(Dictionary<string, string> data, string id) =>
            Value(data, "carmods").Split(',').Any(m => m.StartsWith(id + "|", StringComparison.Ordinal))
            || Stashes(data, id).Any(k => data[k].Split(new[] { ';' }, 3) is var p && p.Length == 3 && p[2].Length > 0);

        private static void Rename(Dictionary<string, string> data, string from, string to)
        {
            if (Value(data, "mycar") == from) data["mycar"] = to;
            if (Value(data, "incar") == from) data["incar"] = to;
            var ride = Value(data, "vehicle");
            if (ride.EndsWith(":" + from, StringComparison.Ordinal)) data["vehicle"] = ride.Substring(0, ride.Length - from.Length) + to;
            var mods = Value(data, "carmods");
            if (mods.Length > 0)
                data["carmods"] = string.Join(",", mods.Split(',').Select(m => m.StartsWith(from + "|", StringComparison.Ordinal) ? to + m.Substring(from.Length) : m));
            foreach (var key in Stashes(data, from))
            {
                data["stash:" + to + key.Substring(6 + from.Length)] = data[key];
                data.Remove(key);
            }
        }

        private static float Distance(string[] car, Keeper keeper)
        {
            var at = car[2].Split(';');
            if (at.Length < 2 || !float.TryParse(at[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                || !float.TryParse(at[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)) return float.MaxValue;
            var here = new Spot(x, y, 0f);
            return keeper.Spawns.Min(s => here.Flat(s));
        }
    }
}
