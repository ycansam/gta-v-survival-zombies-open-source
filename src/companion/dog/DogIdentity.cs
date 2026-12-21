using GTA;

namespace UltimoRefugio.Companion
{
    /// <summary>
    /// Quién es el perro. Los sistemas que recorren peds cercanos (apuntado, detección de infectados)
    /// lo consultan para dejarlo fuera.
    /// </summary>
    internal static class DogIdentity
    {
        public static int Handle { get; set; }

        public static bool IsRottweiler(Ped ped) => ped.Model.Hash == Game.GenerateHash("a_c_rottweiler");

        public static bool Is(Ped ped) => Handle != 0 && ped != null && ped.Handle == Handle;
    }
}
