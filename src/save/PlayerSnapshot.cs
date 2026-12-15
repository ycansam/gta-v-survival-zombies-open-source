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

        public PlayerSnapshot(Fuel fuel, VehicleDamage damage)
        {
            _fuel = fuel;
            _damage = damage;
        }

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
                lines.Add($"vehicle={v.Model.Hash}:{(int)(_fuel.Current(player) ?? 100f)}:{(int)_damage.Life(v)}");
            Lines = lines;
        }

        /// <summary>Armas como "hash:munición".</summary>
        public static List<string> Weapons(Ped player) => Enum.GetValues(typeof(WeaponHash)).Cast<WeaponHash>().Distinct()
            .Where(w => w != WeaponHash.Unarmed && Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, player, (uint)w, false))
            .Select(w => $"{(uint)w}:{Function.Call<int>(Hash.GET_AMMO_IN_PED_WEAPON, player, (uint)w)}").ToList();

        public void Restore(Ped player, Dictionary<string, string> data)
        {
            var position = SaveFile.Point(data, "position");
            if (!position.HasValue) return;
            var at = position.Value;
            float.TryParse(data.TryGetValue("heading", out var text) ? text : "", NumberStyles.Float, Invariant, out float heading);
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
            // Se despeja el sitio: el coche guardado no puede caer encima de otro.
            var current = player.CurrentVehicle;
            if (current != null) player.Task.ClearAllImmediately();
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
            {
                var parts = entry.Split(':');
                if (parts.Length != 2 || !uint.TryParse(parts[0], out uint hash) || !int.TryParse(parts[1], out int ammo)) continue;
                Function.Call(Hash.GIVE_WEAPON_TO_PED, player, hash, ammo, false, false);
                Function.Call(Hash.SET_PED_AMMO, player, hash, ammo);
            }
        }

        private void RestoreVehicle(Ped player, Dictionary<string, string> data, Vector3 at, float heading)
        {
            var parts = data.TryGetValue("vehicle", out var text) ? text.Split(':') : new string[0];
            if (parts.Length < 2 || !int.TryParse(parts[0], out int hash) || !int.TryParse(parts[1], out int fuel)) return;
            var model = new Model(hash);
            if (!model.Request(2000)) return;
            var vehicle = World.CreateVehicle(model, at, heading);
            model.MarkAsNoLongerNeeded();
            if (vehicle == null) return;
            vehicle.IsPersistent = true;
            player.SetIntoVehicle(vehicle, VehicleSeat.Driver);
            _fuel.Set(vehicle, fuel);
            if (parts.Length > 2 && int.TryParse(parts[2], out int life)) _damage.Restore(vehicle, life);
        }

        private static string Point(Vector3 p) => string.Format(Invariant, "{0};{1};{2}", p.X, p.Y, p.Z);
    }
}
