using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using GTA;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>Cuánto tarda cada parte del mod, para cazar tirones: el peor caso de los últimos 10 s.</summary>
    internal sealed class TickTimer
    {
        private const int EveryMs = 10000;
        private readonly Stopwatch _watch = new Stopwatch();
        private readonly Dictionary<string, double> _worst = new Dictionary<string, double>();
        private readonly string _path;
        private int _next;

        public TickTimer(string path) => _path = path;

        public void Start() => _watch.Restart();

        /// <summary>Apunta lo transcurrido desde la marca anterior.</summary>
        public void Mark(string part)
        {
            Breadcrumb.Step("fin de " + part);
            double ms = _watch.Elapsed.TotalMilliseconds;
            if (!_worst.TryGetValue(part, out double worst) || ms > worst) _worst[part] = ms;
            _watch.Restart();
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EveryMs;
            try
            {
                File.WriteAllLines(_path, _worst.OrderByDescending(p => p.Value)
                    .Select(p => $"{p.Value,7:0.0} ms  {p.Key}").ToArray());
            }
            catch (IOException) { }
            _worst.Clear();
        }
    }
}
