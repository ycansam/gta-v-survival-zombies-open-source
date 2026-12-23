using GTA.Math;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Las paredes de un interior retienen el sonido: lo que suena dentro solo se oye dentro de ese mismo interior.
    /// Lo que suena en la calle se oye en todas partes. La vista no depende de esto.
    /// </summary>
    internal static class Acoustics
    {
        public static bool Carries(Vector3 source, Vector3 listener) => Reaches(Indoors.At(source), listener);

        /// <summary>Igual, con el interior del origen ya sabido (0 = a la intemperie).</summary>
        public static bool Reaches(int sourceInterior, Vector3 listener) =>
            sourceInterior == 0 || Indoors.At(listener) == sourceInterior;
    }
}
