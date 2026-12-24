using System;
using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Memory
{
    /// <summary>Qué entra en la foto de los alrededores al guardar y qué se olvida primero. Sin motor de juego, para poder comprobarlo.</summary>
    internal static class SceneRules
    {
        /// <summary>Hasta dónde se apunta al guardar y hasta dónde se levanta antes de colocar al jugador.</summary>
        public const float PhotoRadius = 40f, RaiseRadius = 45f;
        public const int PhotoCap = 24;
        private const float Tilt = 3f;

        public static List<T> Nearest<T>(IEnumerable<T> items, Func<T, float> distance, int max, float radius) =>
            items.Select(i => (Item: i, Distance: distance(i))).Where(p => p.Distance <= radius)
                .OrderBy(p => p.Distance).Take(max).Select(p => p.Item).ToList();

        /// <summary>Con el tope lleno cae antes lo que solo estaba en una foto; después, lo que lleva más sin tocarse.</summary>
        public static IEnumerable<string> EvictionOrder(IEnumerable<string> ids, Func<string, bool> photo, Func<string, int> touched) =>
            ids.OrderBy(k => photo(k) ? 0 : 1).ThenBy(touched);

        public static bool Tilted(float pitch, float roll) => Math.Abs(pitch) > Tilt || Math.Abs(roll) > Tilt;

        /// <summary>
        /// Vehículo recordado que no se levanta porque otro lo va a crear: el que se conducía (lo pone el jugador al cargar)
        /// o el de una misión sin id propio (lo pone la campaña).
        /// </summary>
        public static string CreatedElsewhere(string ride, bool playerGetsIn) =>
            string.IsNullOrEmpty(ride) || !playerGetsIn && ride.StartsWith("mision-") ? null : ride;
    }
}
