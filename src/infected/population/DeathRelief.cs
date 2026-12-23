using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UltimoRefugio.Config;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Historial de muertes del jugador (en disco, sobrevive a la recarga) y el factor de alivio que sale de él.
    /// Sin tipos del juego: se prueba fuera con tools/ReliefTest.
    /// </summary>
    internal sealed class DeathRelief
    {
        private sealed class Death
        {
            public DateTime At;
            public float X, Y;
            public bool Visited;
        }

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private readonly List<Death> _deaths = new List<Death>();
        private readonly string _path;
        private readonly Action<string> _trace;
        private readonly Func<DateTime> _now;
        private string _objective;

        public DeathRelief(string path, Action<string> trace, Func<DateTime> now = null)
        {
            _path = path;
            _trace = trace;
            _now = now ?? (() => DateTime.UtcNow);
            Load();
        }

        public void Record(float x, float y)
        {
            Expire();
            // Volver a contar la zona como no visitada: se reaparece lejos sin que eso la olvide.
            foreach (var death in _deaths) death.Visited = false;
            _deaths.Add(new Death { At = _now(), X = x, Y = y });
            Save();
            _trace(string.Format(Invariant, "alivio: muerte en ({0:0}, {1:0}); {2} en {3:0} m, factor x{4:0.00}",
                x, y, _deaths.Count(d => Near(d, x, y, ReliefSettings.Radius)), ReliefSettings.Radius, Factor(x, y)));
        }

        /// <summary>1 sin ayuda; menor cuanto más se ha muerto cerca de ese punto.</summary>
        public float Factor(float x, float y)
        {
            Expire();
            int worst = 0;
            foreach (var death in _deaths)
                if (Near(death, x, y, ReliefSettings.Radius))
                    worst = Math.Max(worst, _deaths.Count(d => Near(d, death.X, death.Y, ReliefSettings.Radius)));
            return worst >= 3 ? ReliefSettings.ThirdDeath : worst == 2 ? ReliefSettings.SecondDeath : 1f;
        }

        /// <summary>Cuántos quedan de <paramref name="count"/> en ese punto; <paramref name="share"/> (0..1) reparte el redondeo.</summary>
        public int Scale(int count, float x, float y, float share = 0.5f)
        {
            float factor = Factor(x, y);
            if (factor >= 1f || count <= 0) return count;
            float expected = count * factor;
            int whole = (int)expected;
            return whole + (share < expected - whole ? 1 : 0);
        }

        /// <summary>Con el jugador ya en pie: caduca al completar el objetivo o al irse de la zona.</summary>
        public void Update(float x, float y, string objective)
        {
            if (_objective == null) _objective = objective;
            else if (_objective != objective)
            {
                _objective = objective;
                Forget("objetivo completado");
            }
            bool changed = false;
            foreach (var death in _deaths.Where(d => !d.Visited && Near(d, x, y, ReliefSettings.Radius)))
                death.Visited = changed = true;
            int left = _deaths.RemoveAll(d => d.Visited && !Near(d, x, y, ReliefSettings.LeaveDistance));
            if (left > 0) _trace($"alivio: zona abandonada, se olvidan {left} muertes");
            if (changed || left > 0) Save();
        }

        public void Clear()
        {
            _deaths.Clear();
            Save();
        }

        private void Forget(string why)
        {
            if (_deaths.Count == 0) return;
            _trace($"alivio: {why}, se olvidan {_deaths.Count} muertes");
            Clear();
        }

        private void Expire()
        {
            if (_deaths.Count > 0 && _now() - _deaths[_deaths.Count - 1].At > TimeSpan.FromMinutes(ReliefSettings.ForgetMinutes))
                Forget("rato sin morir");
        }

        private static bool Near(Death death, float x, float y, float radius)
        {
            float dx = death.X - x, dy = death.Y - y;
            return dx * dx + dy * dy <= radius * radius;
        }

        private void Load()
        {
            try
            {
                if (!File.Exists(_path)) return;
                foreach (var f in File.ReadAllLines(_path).Select(l => l.Split(';')))
                    if (f.Length == 4 && long.TryParse(f[0], out long ticks) && ticks >= 0 && ticks <= DateTime.MaxValue.Ticks
                        && float.TryParse(f[1], NumberStyles.Float, Invariant, out float x)
                        && float.TryParse(f[2], NumberStyles.Float, Invariant, out float y))
                        _deaths.Add(new Death { At = new DateTime(ticks, DateTimeKind.Utc), X = x, Y = y, Visited = f[3] == "1" });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllLines(_path, _deaths.Select(d => string.Format(Invariant, "{0};{1:0.0};{2:0.0};{3}",
                    d.At.Ticks, d.X, d.Y, d.Visited ? 1 : 0)).ToArray());
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
