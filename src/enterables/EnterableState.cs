using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Enterables
{
    /// <summary>Lo que se guarda de los sitios: cuáles se saquearon (y cuándo se rellenan), dónde se está dentro y cuál es el refugio.</summary>
    internal sealed class EnterableState
    {
        private readonly Dictionary<string, int> _emptyUntil = new Dictionary<string, int>();
        /// <summary>Sitios cuyo interior no se pudo cargar en esta sesión.</summary>
        public readonly HashSet<string> Unavailable = new HashSet<string>();

        public string Current, Refuge;
        public Vector3 Back;

        public bool Looted(string id) => _emptyUntil.TryGetValue(id, out int until) && Game.GameTime < until;

        public void MarkLooted(string id, int ms) => _emptyUntil[id] = Game.GameTime + ms;

        public void Forget(string id) => _emptyUntil.Remove(id);

        public IEnumerable<string> Lines()
        {
            yield return "sitios=" + string.Join(",", _emptyUntil.Where(p => p.Value > Game.GameTime)
                .Select(p => $"{p.Key}:{(p.Value - Game.GameTime) / 1000}"));
            yield return "sitio_actual=" + Current;
            yield return "sitio_refugio=" + Refuge;
            yield return string.Format(CultureInfo.InvariantCulture, "sitio_puerta={0};{1};{2}", Back.X, Back.Y, Back.Z);
        }

        public void Restore(Dictionary<string, string> data)
        {
            foreach (var parts in Saves.SaveFile.List(data, "sitios").Select(e => e.Split(':')))
                if (parts.Length == 2 && int.TryParse(parts[1], out int seconds)) _emptyUntil[parts[0]] = Game.GameTime + seconds * 1000;
            Current = data.TryGetValue("sitio_actual", out var cur) && cur.Length > 0 ? cur : null;
            Refuge = data.TryGetValue("sitio_refugio", out var refuge) && refuge.Length > 0 ? refuge : null;
            Back = Saves.SaveFile.Point(data, "sitio_puerta") ?? Vector3.Zero;
        }
    }
}
