using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Character;
using UltimoRefugio.Vehicles;

namespace UltimoRefugio.Saves
{
    /// <summary>Posición, salud, armas, hora y vehículo del jugador.</summary>
    internal sealed class PlayerSnapshot
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private static readonly string[] Keys = { "position", "heading", "health", "armor", "weapons", "hour", "vehicle" };
        private readonly Fuel _fuel;

        private readonly VehicleDamage _damage;
        private const float RideReach = 6f;

        public PlayerSnapshot(Fuel fuel, VehicleDamage damage)
        {
            _fuel = fuel;
            _damage = damage;
        }

        /// <summary>Id con el que el mundo recuerda un vehículo.</summary>
        public Func<Vehicle, string> IdOf { get; set; }

        /// <summary>Id del coche en el que se ha vuelto a subir al jugador al cargar.</summary>
        public string RideId { get; private set; }

        /// <summary>Última foto válida: es la que se escribe si el jugador ha muerto o está en misión.</summary>
        public List<string> Lines { get; private set; } = new List<string>();

        public void Keep(Dictionary<string, string> data) =>
            Lines = Keys.Where(data.ContainsKey).Select(k => $"{k}={data[k]}").ToList();

        public void Capture(Ped player)
        {
            var lines = new List<string>
            {
                "position=" + Point(player.Position),
                "heading=" + player.Heading.ToString(Invariant),
                $"health={player.Health}",
                $"armor={player.Armor}",
                "weapons=" + string.Join(",", Weapons(player)),
                $"hour={Function.Call<int>(Hash.GET_CLOCK_HOURS)}",
            };
            if (player.CurrentVehicle is Vehicle v)
                lines.Add($"vehicle={v.Model.Hash}:{(int)(_fuel.Current(player) ?? 100f)}:{(int)_damage.Life(v)}:{IdOf?.Invoke(v)}");
            Lines = lines;
        }

        /// <summary>Actualiza solo las armas de la última foto (posición y salud se conservan).</summary>
        public void CaptureWeapons(Ped player)
        {
            var lines = Lines.Where(l => !l.StartsWith("weapons=")).ToList();
            lines.Add("weapons=" + string.Join(",", Weapons(player)));
            Lines = lines;
        }

        /// <summary>Armas como "hash:munición:accesorios".</summary>
        public static List<string> Weapons(Ped player) => UltimoRefugio.Weapons.WeaponNames.Known
            .Where(w => w != (uint)WeaponHash.Unarmed && Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, player, w, false))
            .Select(w => UltimoRefugio.Weapons.WeaponData.Capture(player, w).Serialize()).ToList();

        /// <summary>Cambia el sitio de la foto por el de la misión; el vehículo de la misión lo rehace la campaña.</summary>
        public static void MoveTo(Dictionary<string, string> data, Campaign.ResumeMark mark)
        {
            var at = mark.Safe;
            data["position"] = Point(new Vector3(at.X, at.Y, at.Z));
            data["heading"] = at.Heading.ToString(Invariant);
            data["sitio_actual"] = "";
            if (data.TryGetValue("vehicle", out var ride)
                && mark.Vehicles.Any(v => ride.StartsWith(Game.GenerateHash(v.Model) + ":"))) data.Remove("vehicle");
        }

        /// <summary>Al cargar en un vehículo de la misión lo pone la campaña, donde se guardó: si no, saldrían dos.</summary>
        public static void TakeRide(Dictionary<string, string> data, Campaign.ResumeMark mark, bool restoring)
        {
            if (mark == null) return;
            mark.Riding = null;
            var position = SaveFile.Point(data, "position");
            // Sin devolver al jugador a su sitio, tampoco se le sube a ningún vehículo.
            if (!restoring || !position.HasValue || !data.TryGetValue("vehicle", out var ride)) return;
            int index = mark.Vehicles.FindIndex(v => ride.StartsWith(Game.GenerateHash(v.Model) + ":"));
            if (index < 0) return;
            float.TryParse(data.TryGetValue("heading", out var text) ? text : "", NumberStyles.Float, Invariant, out float heading);
            var vehicle = mark.Vehicles[index];
            var at = position.Value;
            vehicle.At = new Campaign.Spot(at.X, at.Y, at.Z, heading);
            mark.Vehicles[index] = vehicle;
            mark.Riding = vehicle.Id;
            data.Remove("vehicle");
        }

        public void Restore(Ped player, Dictionary<string, string> data)
        {
            RideId = null;
            var position = SaveFile.Point(data, "position");
            if (!position.HasValue) return;
            var at = position.Value;
            float.TryParse(data.TryGetValue("heading", out var text) ? text : "", NumberStyles.Float, Invariant, out float heading);
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
            // Se despeja el sitio: el coche guardado no puede caer encima de otro.
            var current = player.CurrentVehicle;
            if (current != null)
            {
                player.Task.ClearAllImmediately();
                current.Delete();
            }
            foreach (var other in World.GetNearbyVehicles(at, 7f)) other.Delete();
            player.Position = new Vector3(at.X, at.Y, at.Z - 1f);
            player.Heading = heading;
            player.Health = Math.Max(Wardrobe.Floor + 50, SaveFile.Number(data, "health", player.Health));
            player.Armor = SaveFile.Number(data, "armor", player.Armor);
            Function.Call(Hash.SET_CLOCK_TIME, SaveFile.Number(data, "hour", 12), 0, 0);
            GiveWeapons(player, SaveFile.List(data, "weapons"));
            RestoreVehicle(player, data, at, heading);
        }

        public static void GiveWeapons(Ped player, IEnumerable<string> weapons)
        {
            foreach (var entry in weapons)
                UltimoRefugio.Weapons.WeaponData.Parse(entry)?.Give(player, false);
        }

        private void RestoreVehicle(Ped player, Dictionary<string, string> data, Vector3 at, float heading)
        {
            var parts = data.TryGetValue("vehicle", out var text) ? text.Split(':') : new string[0];
            if (parts.Length < 2 || !int.TryParse(parts[0], out int hash) || !int.TryParse(parts[1], out int fuel)) return;
            string id = parts.Length > 3 && parts[3].Length > 0 ? parts[3]
                : data.TryGetValue("incar", out var incar) && incar.Length > 0 ? incar : null;
            var record = SaveFile.List(data, "cars").Select(Memory.CarRecord.Parse).FirstOrDefault(r => r != null && r.Id == id);
            // Si el mundo lo recuerda lejos de aquí, está allí: crear otro lo duplicaría.
            if (record != null)
            {
                if (record.Model != hash || record.Position.DistanceTo2D(at) > RideReach) return;
                at = record.Position;
                heading = record.Heading;
            }
            var model = new Model(hash);
            if (!model.Request(2000)) return;
            var vehicle = World.CreateVehicle(model, at, heading);
            model.MarkAsNoLongerNeeded();
            if (vehicle == null || !vehicle.Exists()) return;
            vehicle.IsPersistent = true;
            RideId = record?.Id;
            player.SetIntoVehicle(vehicle, VehicleSeat.Driver);
            _fuel.Set(vehicle, fuel);
            if (parts.Length > 2 && int.TryParse(parts[2], out int life)) _damage.Restore(vehicle, life);
        }

        private static string Point(Vector3 p) => string.Format(Invariant, "{0};{1};{2}", p.X, p.Y, p.Z);
    }
}
