using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Outbreak
{
    /// <summary>
    /// Carga por niveles, como los LOD: a lo lejos (hasta 450 m) pide el suelo de los asentamientos para que estén listos antes de
    /// que el jugador llegue; a media distancia (150–300 m) su gente y sus objetos ya existen pero congelados y sin IA;
    /// de cerca (menos de 140 m) cobran vida.
    /// </summary>
    internal sealed class SettlementStreamer
    {
        private const float PreloadAt = 450f, Sleep = 160f, Wake = 140f;
        private const int PreloadMs = 700;

        // Se lee cada vez: La Plaza puede cambiar de sitio al medirse.
        private static IEnumerable<Vector3> _centers => OutpostSettings.All.Select(o => o.Position)
            .Concat(StrongholdSettings.All.Select(s => s.Center));
        private readonly HashSet<int> _frozen = new HashSet<int>();
        private int _next;

        /// <summary>El suelo de lo que viene, antes de que se vea.</summary>
        public void Preload(Vector3 player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + PreloadMs;
            foreach (var center in _centers)
            {
                if (center.DistanceTo2D(player) > PreloadAt) continue;
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, center.X, center.Y, center.Z);
                foreach (var offset in new[] { new Vector3(40f, 0f, 0f), new Vector3(-40f, 0f, 0f), new Vector3(0f, 40f, 0f), new Vector3(0f, -40f, 0f) })
                    Function.Call(Hash.REQUEST_COLLISION_AT_COORD, center.X + offset.X, center.Y + offset.Y, center.Z);
            }
        }

        /// <summary>La gente de los asentamientos: congelada si está lejos, viva si está cerca.</summary>
        public void Level(Vector3 player, IEnumerable<Ped> people)
        {
            foreach (var ped in people)
            {
                if (ped == null || !ped.Exists() || ped.IsDead) continue;
                float d = ped.Position.DistanceTo2D(player);
                if (d > Sleep && !ped.IsPositionFrozen && _frozen.Add(ped.Handle)) ped.IsPositionFrozen = true;
                else if (d < Wake && _frozen.Remove(ped.Handle)) ped.IsPositionFrozen = false;
            }
        }
    }
}
