using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Mejoras guardadas de cada vehículo en propiedad: blindaje (0-100) y nivel de tinte (0-3), por su id de ParkedCars.</summary>
    internal sealed class VehicleUpgrades
    {
        public const string Key = "carmods";
        private readonly Dictionary<string, (int Armor, int Tint)> _byId = new Dictionary<string, (int, int)>();

        public string SaveLine => Key + "=" + string.Join(",", _byId.Where(p => p.Value.Armor > 0 || p.Value.Tint > 0)
            .Select(p => string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}", p.Key, p.Value.Armor, p.Value.Tint)));

        public void Load(Dictionary<string, string> data)
        {
            _byId.Clear();
            if (!data.TryGetValue(Key, out var line) || string.IsNullOrEmpty(line)) return;
            foreach (var part in line.Split(','))
            {
                var f = part.Split('|');
                if (f.Length == 3 && int.TryParse(f[1], out int armor) && int.TryParse(f[2], out int tint))
                    _byId[f[0]] = (System.Math.Max(0, System.Math.Min(100, armor)), System.Math.Max(0, System.Math.Min(3, tint)));
            }
        }

        public int Armor(string id) => id != null && _byId.TryGetValue(id, out var v) ? v.Armor : 0;
        public int Tint(string id) => id != null && _byId.TryGetValue(id, out var v) ? v.Tint : 0;

        public void SetArmor(string id, int level) => _byId[id] = (System.Math.Max(0, System.Math.Min(100, level)), Tint(id));
        public void SetTint(string id, int level) => _byId[id] = (Armor(id), System.Math.Max(0, System.Math.Min(3, level)));
    }
}
