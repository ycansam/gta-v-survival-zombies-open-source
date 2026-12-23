using System.Collections.Generic;
using GTA;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>Quién es reparto de la campaña, para que el resto del mod no le quite la invencibilidad.</summary>
    internal static class CastIdentity
    {
        private static readonly HashSet<int> Handles = new HashSet<int>();

        public static void Add(Ped ped) => Handles.Add(ped.Handle);

        public static void Remove(Ped ped) => Handles.Remove(ped.Handle);

        public static bool Is(Ped ped) => Handles.Contains(ped.Handle);
    }
}
