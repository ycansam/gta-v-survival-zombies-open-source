using System.Collections.Generic;
using System.Linq;
using GTA;

namespace UltimoRefugio.Convoys
{
    /// <summary>Un icono pequeño en el mapa por cada muelle válido.</summary>
    internal sealed class DockBlips
    {
        private readonly Dictionary<string, Blip> _blips = new Dictionary<string, Blip>();
        private int _next;

        public void Update(IReadOnlyList<Dock> docks)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + 3000;
            var valid = Dock.Principal(docks);
            foreach (var id in _blips.Keys.Where(k => !valid.Any(d => d.id == k)).ToList()) Remove(id);
            foreach (var dock in valid)
            {
                if (_blips.TryGetValue(dock.id, out var have) && have != null && have.Exists()) continue;
                var blip = World.CreateBlip(dock.Stop);
                blip.Sprite = BlipSprite.Garage;
                blip.Scale = 1.0f;
                blip.Color = BlipColor.Yellow;
                blip.IsShortRange = true;
                blip.Name = "Muelle de carga";
                _blips[dock.id] = blip;
            }
        }

        /// <summary>Borra los iconos de muelle que dejaron recargas anteriores (el juego los conserva sin dueño). Devuelve cuántos.</summary>
        public static int Purge()
        {
            int n = 0;
            foreach (var blip in World.GetAllBlips(BlipSprite.Garage))
                if (blip != null && blip.Exists() && blip.Color == BlipColor.Yellow) { blip.Delete(); n++; }
            return n;
        }

        public void Clear() { foreach (var id in _blips.Keys.ToList()) Remove(id); }

        private void Remove(string id)
        {
            if (_blips[id] != null && _blips[id].Exists()) _blips[id].Delete();
            _blips.Remove(id);
        }
    }
}
