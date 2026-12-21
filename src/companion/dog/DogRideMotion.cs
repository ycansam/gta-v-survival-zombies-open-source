using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Companion
{
    /// <summary>Animaciones del perro sentado: base «sit» y gestos según lo que hace el coche. Un solo sitio donde decide.</summary>
    internal sealed class DogRideMotion
    {
        private const int CooldownMs = 1800, MinClipMs = 600, MaxClipMs = 3000;
        private int _busyUntil, _coolUntil, _prevAt;
        private Vector3 _prev;
        private bool _resume;

        public void Reset()
        {
            _busyUntil = _coolUntil = 0;
            _prevAt = Game.GameTime;
            _prev = Vector3.Zero;
            _resume = true;
        }

        public void Update(Ped dog, Vehicle car, string dict)
        {
            int now = Game.GameTime;
            var local = Function.Call<Vector3>(Hash.GET_ENTITY_SPEED_VECTOR, car, true);
            float dt = (now - _prevAt) / 1000f;
            var delta = local - _prev;
            var before = _prev;
            _prev = local;
            _prevAt = now;
            if (dt < 0.05f) return;
            string clip = Choose(car, local, delta, before, dt, now);
            if (now < _busyUntil) { if (clip != "shunt") return; }
            if (clip == null)
            {
                if (_resume || !DogClips.Playing(dog, dict, "sit")) { DogClips.Play(dog, dict, "sit", -1, true); _resume = false; }
                return;
            }
            if (clip == "shunt") clip = Shunt(delta);
            int ms = System.Math.Max(MinClipMs, System.Math.Min(MaxClipMs, DogClips.Length(dict, clip)));
            DogClips.Play(dog, dict, clip, ms, false);
            _busyUntil = now + ms;
            _resume = true;
            _coolUntil = now + CooldownMs;
        }

        private string Choose(Vehicle car, Vector3 local, Vector3 delta, Vector3 before, float dt, int now)
        {
            // Golpe: cambio brusco de velocidad con colisión.
            if (delta.Length() > 4f && Function.Call<bool>(Hash.HAS_ENTITY_COLLIDED_WITH_ANYTHING, car)) return "shunt";
            if (now < _coolUntil || now < _busyUntil) return null;
            float accel = delta.Y / dt;
            float turn = Function.Call<Vector3>(Hash.GET_ENTITY_ROTATION_VELOCITY, car).Z * local.Y;
            // Al girar a la izquierda (z positivo) el cuerpo se inclina hacia la derecha.
            if (System.Math.Abs(turn) > 3f) return turn > 0f ? "lean_right" : "lean_left";
            if (accel < -5f && before.Y > 3f) return "lean_forwards";
            if (accel > 5f) return "lean_back";
            return null;
        }

        private static string Shunt(Vector3 delta)
        {
            if (System.Math.Abs(delta.X) > System.Math.Abs(delta.Y)) return delta.X > 0f ? "shunt_from_left" : "shunt_from_right";
            return delta.Y < 0f ? "shunt_from_front" : "shunt_from_back";
        }
    }
}
