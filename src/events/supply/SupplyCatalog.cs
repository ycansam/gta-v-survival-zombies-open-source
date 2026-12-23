using UltimoRefugio.Items;

namespace UltimoRefugio.Events.Supply
{
    /// <summary>Un tipo de suceso: qué vehículo deja, de qué lugar salen sus cosas, cuánto y si puede traer una pieza única.</summary>
    internal sealed class SupplyKind
    {
        public string Name, Vehicle;
        public LootPlace Place;
        public int Rolls, UniquePercent;
        public float Quality, Noise;
    }

    internal static class SupplyCatalog
    {
        public const int EverySeconds = 1200, LifeSeconds = 900;

        public static readonly SupplyKind[] All =
        {
            K("Accidente en la carretera", "Blista", LootPlace.CarCivil, 4, 0.2f, 0, 40f),
            K("Convoy militar abandonado", "Barracks", LootPlace.MilDepot, 8, 0.8f, 8, 90f),
            K("Helicóptero accidentado", "Maverick", LootPlace.Military, 6, 0.9f, 12, 120f),
            K("Ambulancia de la evacuación", "Ambulance", LootPlace.Hospital, 7, 0.6f, 3, 60f),
            K("Cargamento abandonado", "Mule", LootPlace.Supermarket, 10, 0.3f, 0, 50f),
            K("Campamento de supervivientes", null, LootPlace.Camp, 7, 0.4f, 5, 40f),
            K("Caja de emergencia", null, LootPlace.FireStation, 5, 0.5f, 0, 30f),
            K("Refugio improvisado", null, LootPlace.Home, 6, 0.4f, 5, 30f),
        };

        private static SupplyKind K(string name, string vehicle, LootPlace place, int rolls, float quality, int unique, float noise) =>
            new SupplyKind { Name = name, Vehicle = vehicle, Place = place, Rolls = rolls, Quality = quality, UniquePercent = unique, Noise = noise };
    }
}
