using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>
    /// Dónde está La Plaza: prueba los emplazamientos en orden, mide el desnivel con una rejilla de suelo
    /// cuando el jugador se acerca y se queda con el primero llano y sin agua. Lo elegido se guarda.
    /// </summary>
    internal sealed class PlazaSite
    {
        private const float Reach = 380f, MaxSlope = 1.5f, Step = 14f, Span = 62f;
        private const int PollMs = 500, PatientMs = 6000;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly string _path;
        private readonly StrongholdSettings.Stronghold _plaza;
        private readonly Action<Vector3, Vector3> _moved;
        private readonly List<(int Index, float Slope)> _measured = new List<(int, float)>();
        private int _index, _next, _since;

        public bool Locked { get; private set; }

        public PlazaSite(string path, StrongholdSettings.Stronghold plaza, Action<Vector3, Vector3> moved)
        {
            _path = path;
            _plaza = plaza;
            _moved = moved;
            if (TryLoad(out var saved)) Settle(saved);
        }

        /// <summary>Mide el candidato actual cuando hay suelo cargado a su alrededor.</summary>
        public void Update(Vector3 player)
        {
            if (Locked) return;
            var candidate = StrongholdSettings.PlazaCandidates[_index];
            if (candidate.At.DistanceTo2D(player) > Reach)
            {
                _since = 0;
                return;
            }
            foreach (var offset in new[] { Vector3.Zero, new Vector3(40f, 0f, 0f), new Vector3(-40f, 0f, 0f),
                new Vector3(0f, 40f, 0f), new Vector3(0f, -40f, 0f) })
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, candidate.At.X + offset.X, candidate.At.Y + offset.Y, candidate.At.Z);
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + PollMs;
            if (_since == 0) _since = Game.GameTime;
            var verdict = Survey(candidate.At, out float slope);
            if (verdict == Reading.Unseen && Game.GameTime - _since < PatientMs) return;
            _since = 0;
            string text = verdict == Reading.Water ? "agua" : verdict == Reading.Busy ? "ocupado" : verdict == Reading.Unseen ? "sin suelo medible" : $"desnivel {slope:0.0} m";
            if (verdict == Reading.Flat && slope <= MaxSlope)
            {
                StuckLog.Add(candidate.At, $"Plaza: elegido «{candidate.Name}» ({text})");
                Lock(_index, slope);
                return;
            }
            StuckLog.Add(candidate.At, $"Plaza: descartado «{candidate.Name}» ({text})");
            _measured.Add((_index, verdict == Reading.Flat ? slope : float.MaxValue));
            if (++_index < StrongholdSettings.PlazaCandidates.Length)
            {
                Move(StrongholdSettings.PlazaCandidates[_index].At);
                return;
            }
            // Ninguno pasa: el menos desnivelado.
            var best = _measured.OrderBy(m => m.Slope).First();
            StuckLog.Add(StrongholdSettings.PlazaCandidates[best.Index].At,
                "Plaza: ningún emplazamiento es llano; se usa el menos desnivelado");
            Lock(best.Index, best.Slope);
        }

        private enum Reading { Flat, Unseen, Water, Busy }

        private static Reading Survey(Vector3 center, out float slope)
        {
            float low = float.MaxValue, high = float.MinValue;
            slope = float.MaxValue;
            int points = (int)(Span / Step);
            for (int i = -points; i <= points; i++)
                for (int j = -points; j <= points; j++)
                {
                    float x = center.X + i * Step, y = center.Y + j * Step;
                    if (new Vector2(i * Step, j * Step).Length() > Span) continue;
                    var ground = new OutputArgument();
                    if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, center.Z + 60f, ground, false)) return Reading.Unseen;
                    float z = ground.GetResult<float>();
                    var water = new OutputArgument();
                    if (Function.Call<bool>(Hash.GET_WATER_HEIGHT_NO_WAVES, x, y, z + 5f, water)
                        && water.GetResult<float>() > z - 0.5f) return Reading.Water;
                    low = Math.Min(low, z);
                    high = Math.Max(high, z);
                }
            slope = high - low;
            // «Sin cosas alrededor»: casas, coches o escombros en el solar lo descartan.
            if (World.GetNearbyProps(center, Span).Length > 12 || World.GetNearbyVehicles(center, Span).Length > 3) return Reading.Busy;
            return Reading.Flat;
        }

        private void Lock(int index, float slope)
        {
            var at = StrongholdSettings.PlazaCandidates[index];
            Locked = true;
            Move(at.At);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllText(_path, string.Format(Invariant, "{0};{1};{2}|{3}|{4:0.0}", at.At.X, at.At.Y, at.At.Z, at.Name, slope));
            }
            catch (IOException) { }
        }

        private void Settle(Vector3 at)
        {
            Locked = true;
            Move(at);
        }

        private void Move(Vector3 at)
        {
            var old = _plaza.Center;
            if (old == at) return;
            _plaza.Center = at;
            _moved?.Invoke(old, at);
        }

        private bool TryLoad(out Vector3 at)
        {
            at = Vector3.Zero;
            if (!File.Exists(_path)) return false;
            var saved = File.ReadAllText(_path).Split('|');
            // Un emplazamiento guardado de una versión anterior (La Mesa…) ya no vale.
            if (saved.Length < 2 || !StrongholdSettings.PlazaCandidates.Any(c => c.Name == saved[1]))
            {
                try { File.Delete(_path); } catch (IOException) { }
                return false;
            }
            var parts = saved[0].Split(';');
            if (parts.Length != 3) return false;
            float x, y, z;
            if (!float.TryParse(parts[0], NumberStyles.Float, Invariant, out x)
                || !float.TryParse(parts[1], NumberStyles.Float, Invariant, out y)
                || !float.TryParse(parts[2], NumberStyles.Float, Invariant, out z)) return false;
            at = new Vector3(x, y, z);
            return true;
        }
    }
}
