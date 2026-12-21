using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>Dónde anidan: exactamente <see cref="Count"/> sitios. El id es el índice y es estable: el guardado recuerda los quemados por su número, así que solo se añade al final. Los dos últimos antiguos (uno en el mar) se retiraron para dejar 22; coordenadas aproximadas.</summary>
    internal static class NestSites
    {
        public const int Count = 22;

        public static readonly Vector3[] All =
        {
            new Vector3(120f, -760f, 45f), new Vector3(-550f, -900f, 24f), new Vector3(830f, -1290f, 26f),
            new Vector3(-1380f, -590f, 30f), new Vector3(960f, -140f, 74f), new Vector3(1960f, 3740f, 32f),
            new Vector3(10f, -1400f, 29f), new Vector3(250f, -1750f, 29f), new Vector3(-180f, -1600f, 34f),
            new Vector3(470f, -600f, 28f), new Vector3(-700f, -250f, 36f), new Vector3(-1100f, -850f, 14f),
            new Vector3(-280f, -650f, 33f), new Vector3(350f, 120f, 103f), new Vector3(-900f, -1150f, 3f),
            new Vector3(1180f, -650f, 62f), new Vector3(790f, -2150f, 29f), new Vector3(-30f, -200f, 52f),
            new Vector3(-1500f, -200f, 53f), new Vector3(1700f, 4930f, 42f), new Vector3(-200f, 6300f, 31f),
            new Vector3(580f, 2740f, 42f), new Vector3(1530f, 3590f, 35f),
        };
    }
}
