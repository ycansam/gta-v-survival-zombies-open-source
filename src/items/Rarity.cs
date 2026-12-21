using System.Drawing;

namespace UltimoRefugio.Items
{
    /// <summary>Rareza de un objeto: color en pantalla y peso de aparición.</summary>
    internal enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

    internal static class RarityInfo
    {
        public static Color Color(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Uncommon: return System.Drawing.Color.FromArgb(76, 175, 80);
                case Rarity.Rare: return System.Drawing.Color.FromArgb(66, 133, 244);
                case Rarity.Epic: return System.Drawing.Color.FromArgb(156, 74, 212);
                case Rarity.Legendary: return System.Drawing.Color.FromArgb(240, 180, 40);
                default: return System.Drawing.Color.FromArgb(150, 150, 150);
            }
        }

        public static string Name(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Uncommon: return "Poco común";
                case Rarity.Rare: return "Raro";
                case Rarity.Epic: return "Épico";
                case Rarity.Legendary: return "Dorado";
                default: return "Común";
            }
        }

        /// <summary>Peso relativo de aparición; cada escalón es unas cuatro veces menos probable.</summary>
        public static float Weight(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Uncommon: return 25f;
                case Rarity.Rare: return 6f;
                case Rarity.Epic: return 1.5f;
                case Rarity.Legendary: return 0.3f;
                default: return 100f;
            }
        }
    }
}
