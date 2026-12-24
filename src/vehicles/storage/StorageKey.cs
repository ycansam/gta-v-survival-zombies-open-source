using System;
using GTA;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Clave estable de un coche para guardar su contenido: la que ya usa ParkedCars, o una por modelo y sitio.</summary>
    internal static class StorageKey
    {
        public static string Of(Vehicle vehicle, ParkedCars parked)
        {
            string id = parked.IdOf(vehicle);
            return id ?? Loose(vehicle);
        }

        /// <summary>La clave de un coche que nadie recuerda aún.</summary>
        public static string Loose(Vehicle vehicle)
        {
            var at = vehicle.Position;
            return $"m{vehicle.Model.Hash}_{(int)Math.Round(at.X / 4f)}_{(int)Math.Round(at.Y / 4f)}";
        }

        /// <summary>Hash FNV-1a de 32 bits (estable entre sesiones, a diferencia de string.GetHashCode).</summary>
        public static uint Fnv1a(string text)
        {
            uint hash = 2166136261;
            foreach (char c in text) hash = (hash ^ c) * 16777619;
            return hash;
        }
    }
}
