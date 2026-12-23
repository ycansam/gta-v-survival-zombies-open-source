using GTA;
using GTA.Math;
using GTA.UI;
using UltimoRefugio.Items;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Interiors
{
    /// <summary>La llave de un edificio: estando allí abre su taquilla privada; lejos, lo señala en el mapa.</summary>
    internal sealed class SiteKey
    {
        private const float Reach = 25f;
        private const int Rolls = 4;

        private readonly WorldItems _items;
        private Blip _blip;

        public SiteKey(WorldItems items) => _items = items;

        public bool Use(int index, Ped player)
        {
            if (index < 0 || index >= InteriorSites.All.Count) return false;
            var site = InteriorSites.All[index];
            if (player.Position.DistanceTo(site.Inside) > Reach)
            {
                if (_blip != null && _blip.Exists()) _blip.Delete();
                _blip = World.CreateBlip(site.Inside);
                _blip.Color = BlipColor.Yellow;
                _blip.Name = "Llave: " + site.Name;
                UltimoRefugio.Ui.Notices.Info($"La llave es de {site.Name}: marcado en el mapa.");
                return false;
            }
            var roller = new LootRoller(() => Spawn.Range(0f, 1f));
            var at = player.Position + player.ForwardVector * 0.9f - new Vector3(0f, 0f, 0.9f);
            for (int i = 0; i < Rolls; i++) _items.Drop(roller.Roll(site.Place, 0.9f), at);
            if (_blip != null && _blip.Exists()) _blip.Delete();
            UltimoRefugio.Ui.Notices.Good($"La llave abre una taquilla privada de {site.Name}.");
            return true;
        }
    }
}
