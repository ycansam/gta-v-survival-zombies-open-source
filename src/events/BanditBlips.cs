using System.Collections.Generic;
using System.Linq;
using GTA;

namespace UltimoRefugio.Events
{
    /// <summary>Cada bandido y hostil, un punto rojo propio en el radar (forma distinta de los infectados), para distinguirlos de los buenos.</summary>
    internal sealed class BanditBlips
    {
        private readonly Dictionary<int, Blip> _blips = new Dictionary<int, Blip>();

        public void Update(IEnumerable<Ped> bandits)
        {
            var live = bandits.Where(p => p != null && p.Exists() && !p.IsDead).ToList();
            var handles = new HashSet<int>(live.Select(p => p.Handle));
            foreach (var handle in _blips.Keys.Where(h => !handles.Contains(h)).ToList())
            {
                if (_blips[handle] != null && _blips[handle].Exists()) _blips[handle].Delete();
                _blips.Remove(handle);
            }
            foreach (var ped in live)
            {
                if (_blips.TryGetValue(ped.Handle, out var have) && have != null && have.Exists()) continue;
                var blip = ped.AddBlip();
                blip.Sprite = UltimoRefugio.Config.BanditSettings.MarkSprite;
                blip.Color = UltimoRefugio.Config.BanditSettings.MarkColor;
                blip.Scale = 0.6f;
                blip.Name = "Bandido";
                blip.IsShortRange = true;
                _blips[ped.Handle] = blip;
            }
        }

        public void Clear()
        {
            foreach (var blip in _blips.Values) if (blip != null && blip.Exists()) blip.Delete();
            _blips.Clear();
        }
    }
}
