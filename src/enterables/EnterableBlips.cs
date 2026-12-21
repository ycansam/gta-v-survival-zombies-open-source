using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;

namespace UltimoRefugio.Enterables
{
    /// <summary>La casita del radar: solo de los sitios cercanos, verde si hay botín, gris si está saqueado, rojo si no se puede entrar.</summary>
    internal sealed class EnterableBlips
    {
        private readonly Dictionary<string, Blip> _blips = new Dictionary<string, Blip>();

        public int Count => _blips.Count;

        public void Update(Vector3 player, EnterableCatalog catalog, EnterableState state)
        {
            var wanted = catalog.All.Where(s => s.Door.DistanceTo2D(player) < EnterableSettings.BlipRadius)
                .OrderBy(s => s.Door.DistanceTo2D(player)).Take(EnterableSettings.MaxBlips).ToList();
            var ids = new HashSet<string>(wanted.Select(s => s.Id));
            foreach (string gone in _blips.Keys.Where(k => !ids.Contains(k)).ToList()) Remove(gone);
            int made = 0;
            foreach (var site in wanted)
            {
                if (!_blips.TryGetValue(site.Id, out var blip) || !blip.Exists())
                {
                    if (made++ >= EnterableSettings.BlipsPerStep) continue;
                    blip = World.CreateBlip(site.Door);
                    blip.Sprite = BlipSprite.Safehouse;
                    blip.Scale = 0.7f;
                    blip.IsShortRange = true;
                    _blips[site.Id] = blip;
                }
                blip.Name = site.Id == state.Refuge ? "Tu refugio" : "Entrar: " + site.Name;
                blip.Color = site.Id == state.Refuge ? BlipColor.Blue : state.Unavailable.Contains(site.Id) ? BlipColor.Red
                    : state.Looted(site.Id) ? BlipColor.Grey : BlipColor.Green;
            }
        }

        public void Clear()
        {
            foreach (string id in _blips.Keys.ToList()) Remove(id);
        }

        private void Remove(string id)
        {
            if (_blips[id].Exists()) _blips[id].Delete();
            _blips.Remove(id);
        }
    }
}
