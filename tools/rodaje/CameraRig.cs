using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace Rodaje
{
    /// <summary>Una cámara de guion que va de una pose a otra alrededor de un ancla, con arranque y frenada suaves.</summary>
    internal sealed class CameraRig
    {
        private Camera _camera;
        private Vector3 _smoothed;

        public void Start()
        {
            _camera = World.CreateCamera(Vector3.Zero, Vector3.Zero, 45f);
            _camera.IsActive = true;
            Function.Call(Hash.SHAKE_CAM, _camera, "HAND_SHAKE", 0.15f);
            Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false);
        }

        /// <summary>Coloca la cámara en el instante <paramref name="t"/> (0..1). snap: sin seguimiento suave.</summary>
        public void Frame(Pose from, Pose to, float t, Vector3 anchor, float heading, bool snap)
        {
            float e = t * t * (3f - 2f * t);
            _smoothed = snap ? anchor : Vector3.Lerp(_smoothed, anchor, 0.15f);
            float angle = (heading + Lerp(from.Angle, to.Angle, e)) * (float)Math.PI / 180f;
            float distance = Lerp(from.Distance, to.Distance, e);
            // Mismo convenio que el juego: rumbo 0 = norte (+Y), positivo hacia el oeste.
            var forward = new Vector3(-(float)Math.Sin(angle), (float)Math.Cos(angle), 0f);
            var look = _smoothed + new Vector3(0f, 0f, Lerp(from.Look, to.Look, e));
            var at = _smoothed + forward * distance + new Vector3(0f, 0f, Lerp(from.Height, to.Height, e));
            // Si hay pared o techo entre la mira y la cámara, se acerca.
            var hit = World.Raycast(look, at, IntersectFlags.Map);
            if (hit.DidHit) at = hit.HitPosition + (look - hit.HitPosition).Normalized * 0.3f;
            _camera.Position = at;
            _camera.PointAt(look);
            _camera.FieldOfView = Lerp(from.Fov, to.Fov, e);
        }

        public void Release()
        {
            Function.Call(Hash.RENDER_SCRIPT_CAMS, false, false, 0, true, false);
            _camera?.Delete();
            _camera = null;
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
