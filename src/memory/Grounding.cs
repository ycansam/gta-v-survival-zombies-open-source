using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Memory
{
    /// <summary>
    /// Ningún coche se enseña en el aire: se ve cuando se ha podido apoyar en el suelo, y esa
    /// postura se recuerda para mostrarlo igual desde lejos.
    /// </summary>
    internal sealed class Grounding
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly Dictionary<string, (Vector3 At, Vector3 Rotation)> _known =
            new Dictionary<string, (Vector3, Vector3)>();
        private readonly string _path;

        public Grounding(string path)
        {
            _path = path;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!File.Exists(path)) return;
            foreach (var p in File.ReadAllLines(path).Select(l => l.Split('|')).Where(p => p.Length == 7))
            {
                var v = new float[6];
                bool ok = true;
                for (int i = 0; i < 6; i++) ok &= float.TryParse(p[i + 1], NumberStyles.Float, Invariant, out v[i]);
                if (ok) _known[p[0]] = (new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], v[5]));
            }
        }

        /// <summary>Apoya un coche quieto; falso si aún no hay suelo cargado y queda oculto.</summary>
        public bool Settle(Vehicle vehicle, string key)
        {
            // La clave incluye el sitio: en otra partida el mismo nombre puede caer en otro lugar.
            key = $"{key}@{(int)vehicle.Position.X};{(int)vehicle.Position.Y}";
            if (_known.TryGetValue(key, out var pose))
            {
                vehicle.PositionNoOffset = pose.At;
                vehicle.Rotation = pose.Rotation;
                vehicle.IsVisible = true;
                return true;
            }
            vehicle.IsPositionFrozen = false;
            bool placed = vehicle.PlaceOnGround();
            vehicle.IsPositionFrozen = true;
            vehicle.IsVisible = placed;
            if (!placed) return false;
            var at = vehicle.Position;
            var rotation = vehicle.Rotation;
            _known[key] = (at, rotation);
            File.AppendAllLines(_path, new[] { string.Format(Invariant, "{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                key, at.X, at.Y, at.Z, rotation.X, rotation.Y, rotation.Z) });
            return true;
        }
    }
}
