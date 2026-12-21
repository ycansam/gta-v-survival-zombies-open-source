using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>Dónde está el taller Mad Max y cómo se monta. Coordenadas sin verificar en juego: ajustar aquí.</summary>
    internal static class MadMaxSite
    {
        /// <summary>Descampado junto a Sandy Shores (la altura se toma del suelo al acercarse).</summary>
        public static readonly Vector3 Center = new Vector3(1985f, 3050f, 47f);
        public const float ShowRadius = 120f, HideRadius = 160f, Reach = 2.6f;
        public const string MechanicModel = "s_m_y_armymech_01", TableModel = "prop_tool_box_04", BlipName = "Taller Mad Max";
        /// <summary>Puestos de exhibición (relativos al centro): rumbo del coche y desplazamiento.</summary>
        public static readonly (Vector3 Offset, float Heading)[] Displays =
        {
            (new Vector3(-9f, 6f, 0f), 70f), (new Vector3(-9f, 12f, 0f), 70f), (new Vector3(9f, 6f, 0f), 250f), (new Vector3(9f, 12f, 0f), 250f),
        };
        /// <summary>Dónde se entrega el coche comprado, delante del taller.</summary>
        public static readonly Vector3 DeliveryOffset = new Vector3(0f, -9f, 0f);
        public const float DeliveryHeading = 180f;
    }
}
