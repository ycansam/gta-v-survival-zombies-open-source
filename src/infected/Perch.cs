using System;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// La presa está subida a algo y no hay camino: en vez de quedarse parados se apiñan debajo,
    /// y arañan hacia arriba. No trepan.
    /// </summary>
    internal sealed class Perch
    {
        private const float Rise = 1.2f, Settle = 0.8f, Forget = 40f, Around = 2.8f, Grab = 1.6f, GrabHeight = 1.9f;
        private bool _on, _walked;

        /// <summary>Encima de él: aunque lo pierda de vista, sabe que está ahí.</summary>
        public static bool Above(Ped hunter, Ped target) => !target.IsInVehicle()
            && target.Position.Z - hunter.Position.Z > Rise && hunter.Position.DistanceTo2D(target.Position) < 15f;

        /// <summary>Al alcance de la mano aunque esté algo más alto.</summary>
        public static bool Grabbable(Ped hunter, Ped target)
        {
            float height = target.Position.Z - hunter.Position.Z;
            return height > 0f && height < GrabHeight && hunter.Position.DistanceTo2D(target.Position) < Grab;
        }

        public bool Stuck(Ped ped, Ped target)
        {
            float height = target.Position.Z - ped.Position.Z, flat = ped.Position.DistanceTo2D(target.Position);
            if (_on) return _on = height > Settle && flat < Forget;
            _walked = false;
            // O está casi en vertical, o lleva un rato sin poder avanzar hacia él.
            return _on = height > Rise && (height > flat * 0.6f || ped.Speed < 0.3f && flat < Forget);
        }

        /// <returns>Verdadero si toca lanzar un zarpazo al aire.</returns>
        public bool Mob(Ped ped, Ped target, float speed)
        {
            if (Grabbable(ped, target)) return false;
            float flat = ped.Position.DistanceTo2D(target.Position);
            // Si ya anduvo y sigue parado, ha topado con la pared: desde ahí araña.
            if (flat > Around && !(_walked && ped.Speed < 0.3f))
            {
                _walked = true;
                // Cada uno busca su hueco alrededor.
                double angle = (ped.Handle * 137 % 360) * Math.PI / 180.0;
                float reach = 0.6f + ped.Handle % 3 * 0.6f;
                var at = target.Position + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * reach;
                // En alto de verdad no hay ruta hasta arriba: se va al suelo de debajo.
                at = Reachable.Below(at, ped.Position);
                // Solo en recta si no hay pared entre medias; si la hay, rodea por el navmesh.
                if (Walls.Between(ped.Position, at, ped))
                    Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, at.X, at.Y, at.Z, speed, 6000, 1f, 0, 0f);
                else
                    Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, ped, at.X, at.Y, ped.Position.Z, speed, 6000, 0f, 0.5f);
                return false;
            }
            Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, ped, target, 500);
            int roll = Spawn.Next(0, 100);
            return roll < 75;
        }

        public void Reset() => _on = false;
    }
}
