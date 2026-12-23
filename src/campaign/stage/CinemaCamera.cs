using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>Cámaras de las escenas: plano fijo, travelling y seguimiento.</summary>
    internal sealed class CinemaCamera
    {
        private const float FarAway = 60f;
        private Camera _from, _to;
        private Entity _followed;
        private Vector3 _look;
        private bool _shot;
        private float _distance, _height;

        public void Shot(Vector3 from, Vector3 lookAt, float fov, Vector3? moveTo, float seconds)
        {
            _followed = null;
            var previous = (_from, _to);
            // Lejos del jugador hay que pedir el mapa de donde mira la cámara; cerca, pedirlo descoloca los interiores.
            if (Game.Player.Character.Position.DistanceTo(lookAt) > FarAway)
                Function.Call(Hash.SET_FOCUS_POS_AND_VEL, lookAt.X, lookAt.Y, lookAt.Z, 0f, 0f, 0f);
            else Function.Call(Hash.CLEAR_FOCUS);
            var start = ShotFraming.Place(from, lookAt, out _look);
            _from = Make(start, _look, fov);
            _to = moveTo.HasValue ? Make(ShotFraming.Place(moveTo.Value, lookAt, out _), _look, fov) : null;
            _shot = true;
            UltimoRefugio.Diagnostics.StuckLog.Trace($"campaña: plano mira=({lookAt.X:0.0},{lookAt.Y:0.0},{lookAt.Z:0.0}) " +
                $"cámara pedida=({from.X:0.0},{from.Y:0.0},{from.Z:0.0}) usada=({start.X:0.0},{start.Y:0.0},{start.Z:0.0}) " +
                $"jugador a {Game.Player.Character.Position.DistanceTo(lookAt):0} m");
            _from.IsActive = true;
            Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false);
            if (_to != null) Function.Call(Hash.SET_CAM_ACTIVE_WITH_INTERP, _to, _from, (int)(seconds * 1000f), 1, 1);
            previous._from?.Delete();
            previous._to?.Delete();
        }

        public void Follow(Entity target, float distance, float height)
        {
            if (target == null || !target.Exists()) return;
            var at = target.Position - target.ForwardVector * distance + new Vector3(0f, 0f, height);
            Shot(at, target.Position, 45f, null, 0f);
            _followed = target;
            _distance = distance;
            _height = height;
        }

        /// <summary>Verdadero una vez por cada plano nuevo.</summary>
        public bool TakeShot()
        {
            bool shot = _shot;
            _shot = false;
            return shot;
        }

        public void Update()
        {
            if (_from == null) return;
            Light();
            if (_followed == null || !_followed.Exists()) return;
            var want = _followed.Position - _followed.ForwardVector * _distance + new Vector3(0f, 0f, _height);
            _from.Position = Vector3.Lerp(_from.Position, ShotFraming.Place(want, _followed.Position, out _look), 0.05f);
            _from.PointAt(_look);
        }

        // De noche o a cubierto, una luz suave sobre lo que se mira.
        private void Light()
        {
            if (!Night.Is && !Indoors.Is(Game.Player.Character)) return;
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, _look.X, _look.Y, _look.Z + 1.8f, 255, 244, 230, 10f, 1.2f);
        }

        public void Release()
        {
            if (_from == null) return;
            Function.Call(Hash.RENDER_SCRIPT_CAMS, false, true, 600, true, false);
            Function.Call(Hash.CLEAR_FOCUS);
            _from.Delete();
            _to?.Delete();
            _from = _to = null;
            _followed = null;
        }

        private static Camera Make(Vector3 at, Vector3 lookAt, float fov)
        {
            var camera = World.CreateCamera(at, Vector3.Zero, fov);
            camera.PointAt(lookAt);
            return camera;
        }
    }
}
