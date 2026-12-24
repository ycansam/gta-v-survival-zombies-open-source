using System;

namespace UltimoRefugio.Vehicles
{
    internal enum DoorSection { None, Front, Rear }

    /// <summary>
    /// Junto a qué puerta se está, en coordenadas del vehículo (+Y hacia el morro). Los huesos de las puertas marcan la
    /// bisagra, en su borde delantero: cada puerta ocupa desde su bisagra hacia atrás. Sin tipos del juego.
    /// </summary>
    internal static class DoorReach
    {
        private const float Outward = 1.5f, Inward = 0.4f, AheadOfHinge = 0.6f, FrontLength = 1.6f, RearLength = 1.4f, AnchorBack = 0.6f;

        /// <param name="rearHinge">Nulo si no tiene puertas traseras.</param>
        public static DoorSection At(float x, float y, float halfWidth, float frontHinge, float? rearHinge)
        {
            float side = Math.Abs(x);
            if (side < halfWidth * Inward || side > halfWidth + Outward || y > frontHinge + AheadOfHinge) return DoorSection.None;
            if (y > (rearHinge ?? frontHinge - FrontLength)) return DoorSection.Front;
            return rearHinge.HasValue && y >= rearHinge.Value - RearLength ? DoorSection.Rear : DoorSection.None;
        }

        /// <summary>A qué altura del largo se pone el aviso: en el centro de la puerta, no en la bisagra.</summary>
        public static float Anchor(DoorSection section, float frontHinge, float? rearHinge) =>
            section == DoorSection.Rear ? rearHinge.Value - AnchorBack
            : (frontHinge + (rearHinge ?? frontHinge - 2f * AnchorBack)) / 2f;
    }
}
