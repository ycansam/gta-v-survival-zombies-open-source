using GTA.Math;
using UltimoRefugio.Items;

namespace UltimoRefugio.Config
{
    /// <summary>Sitios del mapa cuyo botín exterior es el suyo y no el del terreno.</summary>
    internal static class LootSites
    {
        private const float Radius = 40f;

        private static readonly (LootPlace Place, float X, float Y)[] All =
        {
            // Tiendas de ropa (de mlo.txt) y almacén textil.
            (LootPlace.ClothingStore, -3171f, 1048f), (LootPlace.ClothingStore, 124f, -219f), (LootPlace.ClothingStore, -1194f, -772f),
            (LootPlace.ClothingStore, 617f, 2759f), (LootPlace.ClothingStore, -1102f, 2710f), (LootPlace.ClothingStore, 5f, 6513f),
            (LootPlace.ClothingStore, 1693f, 4824f), (LootPlace.ClothingStore, 425f, -805f), (LootPlace.ClothingStore, -823f, -1074f),
            (LootPlace.ClothingStore, 1196f, 2710f), (LootPlace.ClothingStore, 76f, -1394f), (LootPlace.ClothingStore, -165f, -304f),
            (LootPlace.ClothingStore, -710f, -151f), (LootPlace.ClothingStore, -1448f, -237f),
            (LootPlace.Textile, 717f, -974f),
            // Coordenadas aproximadas, sin verificar.
            (LootPlace.Restaurant, -1190f, -890f), (LootPlace.Restaurant, 80f, 285f), (LootPlace.Restaurant, -2193f, 4290f),
            (LootPlace.Construction, -141f, -950f), (LootPlace.Construction, -120f, -977f),
            (LootPlace.Camp, 60f, 3700f), (LootPlace.Camp, -1170f, 4925f), (LootPlace.Camp, 1440f, 6335f),
        };

        /// <summary>El sitio que cubre el punto (distancia en planta); nulo si ninguno.</summary>
        public static LootPlace? At(Vector3 at)
        {
            foreach (var site in All)
            {
                float dx = at.X - site.X, dy = at.Y - site.Y;
                if (dx * dx + dy * dy < Radius * Radius) return site.Place;
            }
            return null;
        }
    }
}
