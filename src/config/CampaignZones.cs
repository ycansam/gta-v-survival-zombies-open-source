using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>Zonas azules de la campaña: la casa del principio y el refugio de Daniel. Ningún infectado nace dentro.</summary>
    internal static class CampaignZones
    {
        public static readonly (string Name, Vector3 Center, float Radius)[] All =
        {
            ("Zona azul: casa de Strawberry", new Vector3(-14f, -1440f, 31f), 35f),
            ("Zona azul: refugio de Tongva", new Vector3(-1886f, 2050f, 140f), 60f),
        };
    }
}
