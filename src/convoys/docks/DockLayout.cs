using System;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Convoys
{
    /// <summary>Un elemento fijo del decorado de un muelle, en coordenadas del muelle (a lo largo del rumbo y al lado; side > 0 = derecha).</summary>
    internal readonly struct DockMark
    {
        public readonly string Model;
        public readonly float Along, Side, Turn, Radius;

        public DockMark(string model, float along, float side, float turn, float radius)
        {
            Model = model; Along = along; Side = side; Turn = turn; Radius = radius;
        }
    }

    /// <summary>
    /// El decorado de todos los muelles: siempre la misma fórmula sobre el muelle guardado, así que queda en el mismo sitio cada sesión.
    /// Todo va a más de 5 m del eje y entre −40 y +6,5 m: fuera del paso del camión y del remolque, en la entrada y en la salida.
    /// </summary>
    internal static class DockLayout
    {
        public const int Version = 3;

        public static readonly DockMark[] Marks = Build();

        /// <summary>Puestos de los dos guardias (a lo largo, al lado, giro, arma).</summary>
        public static readonly (float Along, float Side, float Turn, WeaponHash Weapon)[] Posts =
        {
            (-7f, 7.5f, 180f, WeaponHash.CarbineRifle),
            (-3f, 7.5f, 0f, WeaponHash.PumpShotgun),
            // Solo de noche: dos más, al otro lado del carril.
            (-14f, -7.5f, 180f, WeaponHash.CarbineRifle),
            (4f, -7.5f, 0f, WeaponHash.CarbineRifle),
        };

        public static Vector3 At(Dock dock, float along, float side)
        {
            var forward = dock.Forward;
            return dock.Stop + forward * along + new Vector3(forward.Y, -forward.X, 0f) * side;
        }

        private static DockMark[] Build()
        {
            var list = new System.Collections.Generic.List<DockMark>();
            // Conos sueltos, sin formar filas rectas: separación y distancia al eje desiguales (siempre a ≥5 m del eje y a ≥3 m entre sí).
            float[] left = { -31f, -25.5f, -18.5f, -13f, -5.5f, 0.5f, 5.5f };
            float[] leftSide = { -5.2f, -6.1f, -5.0f, -5.8f, -5.3f, -6.4f, -5.1f };
            float[] right = { -29f, -22f, -16.5f, -10.5f, -6.5f, -1f, 6f };
            float[] rightSide = { 5.6f, 5.0f, 6.2f, 5.3f, 5.9f, 5.1f, 6.0f };
            for (int i = 0; i < left.Length; i++)
            {
                list.Add(new DockMark("prop_roadcone02a", left[i], leftSide[i], 37f * i, 0.3f));
                list.Add(new DockMark("prop_roadcone02a", right[i], rightSide[i], 53f * i, 0.3f));
            }
            list.Add(new DockMark("prop_barrier_work05", 6.5f, -6.3f, 90f, 1.2f));
            list.Add(new DockMark("prop_barrier_work05", 6.5f, 6.3f, 90f, 1.2f));
            list.Add(new DockMark("prop_mp_arrow_barrier_01", -40f, 6.5f, 180f, 1.4f));
            list.Add(new DockMark("prop_mb_sandblock_01", -5f, 9.3f, 0f, 1.6f));
            list.Add(new DockMark("prop_worklight_03b", 2f, 9.5f, 0f, 1f));
            list.Add(new DockMark("prop_worklight_03b", -12f, -9.5f, 0f, 1f));
            var marks = list.ToArray();
            // Invariante: nada invade la huella del camión (±Half) ni se sale del tramo recto probado.
            foreach (var m in marks)
                if (Math.Abs(m.Side) - DockGeometry.Half < m.Radius + 0.5f || m.Along < -40f || m.Along > 6.5f)
                    throw new InvalidOperationException("DockLayout: elemento dentro del paso del camión: " + m.Model);
            return marks;
        }
    }
}
