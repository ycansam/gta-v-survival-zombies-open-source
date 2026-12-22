using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Enterables
{
    /// <summary>
    /// Sitios del catálogo cuya puerta del CSV cae dentro del edificio (mismo XY que el centro del interior): busca una acera
    /// alcanzable cerca del edificio, una sola vez, y la guarda en puertas.txt (`id|x;y;z`) sin tocar interiores.csv.
    /// </summary>
    internal sealed class DoorRelocator
    {
        private const float InsideRadius = 15f, NearPlayer = 80f;
        private const int MaxTries = 3;

        private readonly string _path;
        private readonly Dictionary<string, Vector3> _doors = new Dictionary<string, Vector3>();
        private readonly Dictionary<string, int> _tries = new Dictionary<string, int>();
        private int _next;

        public DoorRelocator(string folder)
        {
            _path = Path.Combine(folder, "puertas.txt");
            Load();
        }

        /// <summary>Aplica las puertas guardadas a los sitios (al arrancar).</summary>
        public void Apply(IEnumerable<EnterableSite> sites)
        {
            foreach (var site in sites)
                if (_doors.TryGetValue(site.Id, out var door)) { site.Door = door; site.DoorNeedsGround = false; }
        }

        /// <summary>Calcula, de uno en uno, la puerta de los sitios con puerta dentro del edificio que estén cerca del jugador.</summary>
        public void Update(Vector3 at, IEnumerable<EnterableSite> sites)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + 1000;
            foreach (var site in sites)
            {
                var def = site.Interior;
                if (def == null || site.Direct || site.Generated || site.Id != def.Id || _doors.ContainsKey(site.Id)) continue;
                if (site.Door.DistanceTo2D(def.Center) >= InsideRadius || def.Center.DistanceTo2D(at) > NearPlayer) continue;
                _tries.TryGetValue(site.Id, out int tries);
                if (tries >= MaxTries) continue;
                _tries[site.Id] = tries + 1;
                if (Find(def.Center, at.Z, out var door))
                {
                    _doors[site.Id] = door;
                    site.Door = door;
                    site.DoorNeedsGround = false;
                    Save();
                    Diagnostics.StuckLog.Trace($"[sitios] puerta nueva id={site.Id} en ({door.X:0.0},{door.Y:0.0},{door.Z:0.0})");
                }
                else Diagnostics.StuckLog.Trace($"[sitios] puerta sin acera id={site.Id} intento={tries + 1}");
                return;
            }
        }

        // Anillos crecientes alrededor del centro: la primera acera segura en la calle (sin interior) y a la altura del suelo.
        private static bool Find(Vector3 center, float hintZ, out Vector3 door)
        {
            foreach (float r in new[] { 0f, 12f, 25f, 40f })
                for (int k = 0; k < (r == 0f ? 1 : 8); k++)
                {
                    double a = k * Math.PI / 4;
                    float x = center.X + (float)Math.Cos(a) * r, y = center.Y + (float)Math.Sin(a) * r;
                    var output = new OutputArgument();
                    if (!Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, x, y, hintZ, true, output, 16)) continue;
                    var p = output.GetResult<Vector3>();
                    if (Indoors.At(p) != 0) continue;
                    if (!Spawn.Ground(p, out var ground) || Math.Abs(p.Z - ground.Z) >= 2f) continue;
                    door = new Vector3(p.X, p.Y, ground.Z);
                    return true;
                }
            door = Vector3.Zero;
            return false;
        }

        private void Load()
        {
            try
            {
                if (!File.Exists(_path)) return;
                foreach (string raw in File.ReadAllLines(_path))
                {
                    string[] f = raw.Trim().Split('|');
                    if (f.Length != 2 || f[0].StartsWith("#")) continue;
                    string[] p = f[1].Split(';');
                    if (p.Length == 3 && float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                        && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)
                        && float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
                        _doors[f[0]] = new Vector3(x, y, z);
                }
            }
            catch (Exception) { }
        }

        private void Save()
        {
            try
            {
                var lines = new List<string>();
                foreach (var pair in _doors)
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "{0}|{1:0.00};{2:0.00};{3:0.00}", pair.Key, pair.Value.X, pair.Value.Y, pair.Value.Z));
                File.WriteAllLines(_path, lines);
            }
            catch (Exception) { }
        }
    }
}
