namespace UltimoRefugio.Campaign
{
    /// <summary>Las 18 misiones en orden.</summary>
    internal static class CampaignBook
    {
        public static Mission[] Build() => new[]
        {
            Act1.AnOrdinaryNight(), Act1.Waking(), Act1.Rescue(), Act1.Shelter(),
            Act2.Supplies(), Act2.Signal(), Act2.Hospital(), Act2.Dog(), Act2.Photograph(), Act2.Missing(),
            Act3.Convoy(), Act3.Immune(), Act3.Laboratory(), Act3.Reunion(), Act3.Flight(),
            Act4.Airport(), Act4.LastHope(), Act4.Silence(),
        };
    }
}
