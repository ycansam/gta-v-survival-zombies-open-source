using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>
    /// Las posiciones de cámara del guion son aproximadas: aquí se corrige cada plano contra el mundo real,
    /// para que no quede bajo el suelo, dentro de una pared o por encima de un techo.
    /// </summary>
    internal static class ShotFraming
    {
        // Mapa y objetos; los personajes no tapan.
        private const IntersectFlags Solid = (IntersectFlags)(1 | 16);
        private const float Gap = 0.35f, Clear = 1.4f, Aerial = 40f;

        /// <param name="look">Adónde debe mirar la cámara, ya sacado de bajo el suelo.</param>
        public static Vector3 Place(Vector3 camera, Vector3 lookAt, out Vector3 look)
        {
            camera = AboveGround(camera);
            look = AboveGround(lookAt);
            var target = look + new Vector3(0f, 0f, 0.6f);
            var offset = camera - target;
            float wanted = offset.Length();
            // Planos aéreos: un edificio junto a lo que se mira acercaría la cámara.
            if (wanted > Aerial) return camera;
            var best = Reach(target, camera);
            float free = best.DistanceTo(target);
            if (free >= Math.Min(Clear, wanted)) return best;
            // Tapado: se prueba a rodear lo que se mira y se queda el lado más despejado.
            for (int quarter = 1; quarter < 4; quarter++)
            {
                double angle = quarter * Math.PI / 2.0;
                float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
                var turned = target + new Vector3(offset.X * cos - offset.Y * sin, offset.X * sin + offset.Y * cos, offset.Z);
                var candidate = Reach(target, turned);
                float distance = candidate.DistanceTo(target);
                if (distance > free) { best = candidate; free = distance; }
            }
            // Ni rodeando hay hueco: sobre la cabeza del jugador, que siempre es un sitio válido.
            return free >= 0.8f ? best : Game.Player.Character.Position + new Vector3(0f, 0f, 0.8f);
        }

        // Hasta donde se llega en línea recta desde lo que se mira.
        private static Vector3 Reach(Vector3 target, Vector3 camera)
        {
            var hit = World.Raycast(target, camera, Solid, Game.Player.Character);
            if (!hit.DidHit) return camera;
            var back = (target - hit.HitPosition).Normalized;
            return hit.HitPosition + back * Gap;
        }

        // Solo al aire libre: en interiores la altura del suelo engaña (hay plantas encima y debajo).
        private static Vector3 AboveGround(Vector3 at)
        {
            if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, at.X, at.Y, at.Z) != 0) return at;
            float ground = World.GetGroundHeight(at + new Vector3(0f, 0f, 40f));
            // Cero es «sin cargar»; muy por encima es un tejado o un puente, no el suelo del sitio.
            if (ground == 0f || at.Z >= ground + 0.4f || ground - at.Z > 15f) return at;
            return new Vector3(at.X, at.Y, ground + 1.2f);
        }
    }
}
