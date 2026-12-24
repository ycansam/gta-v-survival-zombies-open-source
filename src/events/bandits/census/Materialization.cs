using UltimoRefugio.Config;

namespace UltimoRefugio.Events.Bandits.Census
{
    /// <summary>Cuándo un grupo del censo puede tomar cuerpo.</summary>
    internal static class Materialization
    {
        /// <param name="visible">El sitio está a la vista de la cámara.</param>
        /// <param name="embodied">Grupos de bandidos que ya tienen cuerpo.</param>
        public static bool Allowed(float distance, bool visible, int embodied) =>
            distance <= BanditSettings.MaterializeRadius
            && distance >= BanditSettings.NeverCloserThan
            && (!visible || distance >= BanditSettings.SeenFromRadius)
            && (embodied < BanditSettings.NearGroups || distance <= BanditSettings.CrowdedRadius);
    }
}
