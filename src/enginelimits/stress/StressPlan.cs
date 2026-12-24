using System;
using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.EngineLimits.Stress
{
    internal enum StressKind { Peds, Props, Vehicles }

    /// <summary>Escalones de la prueba y colocación de lo que se crea. Sin tipos del juego.</summary>
    internal static class StressPlan
    {
        private static readonly int[] Peds = { 100, 150, 200, 230, 250, 256, 280, 320, 340, 400 };
        private static readonly int[] Props = { 500, 1000, 1500, 2000, 2250, 2500, 2750, 3000, 3500, 4000, 5000 };
        private static readonly int[] Vehicles = { 50, 100, 130, 150, 200, 250, 300 };

        /// <summary>Hueco que nunca se toca: llenar una reserva cierra el juego.</summary>
        public static int Margin(StressKind kind) => kind == StressKind.Props ? 150 : 10;

        /// <summary>
        /// Totales del mundo a alcanzar: los de la lista por encima de lo que ya hay, dentro del máximo pedido y de la
        /// capacidad con su margen.
        /// </summary>
        public static List<int> Targets(StressKind kind, int current, int capacity, int max)
        {
            var steps = kind == StressKind.Peds ? Peds : kind == StressKind.Props ? Props : Vehicles;
            int top = capacity > 0 ? Math.Min(max, capacity - Margin(kind)) : max;
            return steps.Where(s => s > current && s <= top).ToList();
        }

        /// <summary>Casilla i-ésima de una espiral cuadrada que deja libre el centro.</summary>
        public static (float X, float Y) Offset(int index, float spacing, int clearRings)
        {
            int ring = clearRings + 1, left = index;
            while (left >= ring * 8) left -= ring++ * 8;
            int side = left / (ring * 2), step = left % (ring * 2);
            int x = side == 0 ? -ring + step : side == 1 ? ring : side == 2 ? ring - step : -ring;
            int y = side == 0 ? -ring : side == 1 ? -ring + step : side == 2 ? ring : ring - step;
            return (x * spacing, y * spacing);
        }
    }
}
