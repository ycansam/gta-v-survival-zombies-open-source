using UltimoRefugio.Audio;
using UltimoRefugio.Infected;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;
using UltimoRefugio.Survivors;
using UltimoRefugio.Vehicles;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>Monta la campaña con las piezas del mod que necesita.</summary>
    internal static class CampaignFactory
    {
        public static CampaignHost Create(Factions factions, Horde horde, NoiseSense noise, Mixer mixer, Soundtrack music,
            string folder, Inventory inventory, WorldItems ground, Fuel fuel, Convoys.RoadGraph roads, Memory.ParkedCars cars)
        {
            var settler = new SpotSettler();
            return new CampaignHost(new GtaStage(new CastDirector(new CastSpawner(factions, fuel, settler), fuel, roads, new MissionFleet(cars)),
                new HostileGroups(horde, noise, factions), new CampaignSound(mixer, music, folder),
                new PlayerStage(inventory, ground, settler), settler));
        }
    }
}
