using System;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Convoys;

namespace UltimoRefugio.Survivors
{
    /// <summary>
    /// Comportamiento de combate vivo para los militares y guardias: usan cobertura, se desplazan lateralmente al disparar
    /// y, si algo se interpone, no disparan: buscan otro sitio desde el que se vea al objetivo.
    /// </summary>
    internal static class Tactics
    {
        private static readonly Random Dice = new Random();

        /// <summary>Atributos de combate para que se muevan en lugar de quedarse clavados (cobertura, desplazamientos laterales).</summary>
        public static void Lively(Ped ped)
        {
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 0, true);   // usar cobertura
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 4, true);   // decisiones dinámicas de desplazamiento
            Function.Call(Hash.SET_PED_COMBAT_MOVEMENT, ped, 1);            // defensivo: se mueve entre coberturas
        }

        /// <summary>
        /// Un punto cercano desde el que se ve al objetivo sin nada de por medio; nulo si no hay.
        /// </summary>
        /// <param name="around">Punto del que no debe alejarse (su puesto).</param>
        public static Vector3? FiringSpot(Ped soldier, Ped target, Vector3 around, float minStep, float maxStep, float leash)
        {
            for (int tries = 0; tries < 14; tries++)
            {
                double angle = Dice.NextDouble() * Math.PI * 2.0;
                float radius = minStep + (float)Dice.NextDouble() * (maxStep - minStep);
                var spot = soldier.Position + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * radius;
                if (spot.DistanceTo2D(around) > leash) continue;
                if (GuardDuty.Clear(soldier, spot, target)) return spot;
            }
            return null;
        }

        /// <summary>Va andando a un punto, apuntando al objetivo mientras se mueve.</summary>
        public static void Go(Ped soldier, Vector3 spot, int ms) =>
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, soldier, spot.X, spot.Y, soldier.Position.Z, 1.6f, ms, 1f, false, 0f);
    }
}
