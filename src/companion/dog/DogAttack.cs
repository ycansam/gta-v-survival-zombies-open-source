using GTA;
using GTA.Native;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Companion
{
    /// <summary>
    /// Ataque con animaciones (rottweiler): llegar a 1,8 m, parar, encararse, reproducir «attack» y aplicar el daño
    /// a mitad del clip, una vez por golpe. Sin diccionarios (otro modelo o no cargan en 3 s) devuelve Available falso
    /// y el llamante usa el mordisco sin animación.
    /// </summary>
    internal sealed class DogAttack
    {
        private const string Core = "creatures@rottweiler@melee@streamed_core@", Taunts = "creatures@rottweiler@melee@streamed_taunts@";
        private const float Reach = 1.8f, HitReach = 2.3f, FacingDot = 0.8f;
        private const int LoadMs = 3000, TurnMs = 600, PauseMs = 350, MinClipMs = 500, MaxClipMs = 2500;
        private enum Phase { Idle, Turn, Swing }
        private readonly DogBite _bite;
        private Phase _phase;
        private int _startedAt, _clipMs, _coolUntil, _requestedAt, _tauntTarget;
        private bool _hit, _failed, _loaded;
        private string _clip;

        public DogAttack(DogBite bite) { _bite = bite; }

        /// <summary>Hay animaciones utilizables: modelo rottweiler y diccionarios cargados.</summary>
        public bool Available { get; private set; }

        /// <summary>Verdadero mientras el ataque lleva el control del perro (parado, encarando o golpeando).</summary>
        public bool Update(Ped dog, Ped target)
        {
            if (!CheckDicts(dog)) return false;
            int now = Game.GameTime;
            float distance = dog.Position.DistanceTo(target.Position);
            if (_phase == Phase.Swing) return Swing(dog, target, now);
            if (_phase == Phase.Turn) return Turn(dog, target, now);
            if (now < _coolUntil) return distance <= Reach;
            if (distance > Reach) { Taunt(dog, target, distance); return false; }
            dog.Task.ClearAll();
            Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, dog, target, TurnMs);
            _phase = Phase.Turn;
            _startedAt = now;
            Breadcrumb.Step($"perro: encara {target.Handle} a {distance:0.0} m");
            return true;
        }

        /// <summary>El estado deja de ser ataque: se corta el golpe.</summary>
        public void Cancel(Ped dog)
        {
            if (_phase == Phase.Idle) return;
            _phase = Phase.Idle;
            if (dog.Exists()) dog.Task.ClearAll();
        }

        private bool Turn(Ped dog, Ped target, int now)
        {
            if (Facing(dog, target) || now - _startedAt > TurnMs) return StartSwing(dog, target, now);
            return true;
        }

        private bool StartSwing(Ped dog, Ped target, int now)
        {
            // A ras de suelo o caído: el golpe contra el suelo.
            _clip = target.IsRagdoll ? "ground_attack_0" : "attack";
            _clipMs = System.Math.Max(MinClipMs, System.Math.Min(MaxClipMs, DogClips.Length(Core, _clip)));
            Function.Call(Hash.TASK_PLAY_ANIM, dog, Core, _clip, 4f, -4f, _clipMs, 0, 0f, false, false, false);
            _phase = Phase.Swing;
            _startedAt = now;
            _hit = false;
            Breadcrumb.Step($"perro: {_clip} a {target.Handle}");
            return true;
        }

        private bool Swing(Ped dog, Ped target, int now)
        {
            int elapsed = now - _startedAt;
            if (!_hit)
            {
                float t = Function.Call<float>(Hash.GET_ENTITY_ANIM_CURRENT_TIME, dog, Core, _clip);
                // Hacia la mitad del clip; si la lectura del clip falla, por tiempo.
                if (t >= 0.5f || elapsed >= _clipMs * 6 / 10)
                {
                    _hit = true;
                    if (dog.Position.DistanceTo(target.Position) <= HitReach) _bite.Apply(dog, target);
                }
            }
            if (elapsed < _clipMs) return true;
            _phase = Phase.Idle;
            _coolUntil = now + PauseMs;
            return true;
        }

        // Gruñido una vez por objetivo, con el cuerpo superior para no parar la carrera.
        private void Taunt(Ped dog, Ped target, float distance)
        {
            if (_tauntTarget == target.Handle || distance > 12f || !DogClips.Loaded(Taunts)) return;
            _tauntTarget = target.Handle;
            Function.Call(Hash.TASK_PLAY_ANIM, dog, Taunts, Spawn.Next(0, 2) == 0 ? "taunt_01" : "taunt_02", 4f, -4f, 900, 48, 0f, false, false, false);
        }

        private static bool Facing(Ped dog, Ped target)
        {
            var to = target.Position - dog.Position;
            to.Z = 0f;
            to.Normalize();
            return GTA.Math.Vector3.Dot(dog.ForwardVector, to) > FacingDot;
        }

        private bool CheckDicts(Ped dog)
        {
            if (_failed) return Available = false;
            if (!DogIdentity.IsRottweiler(dog)) { _failed = true; return Available = false; }
            if (_requestedAt == 0) _requestedAt = Game.GameTime;
            DogClips.Request(Core);
            DogClips.Request(Taunts);
            if (!_loaded && DogClips.Loaded(Core)) { _loaded = true; Breadcrumb.Step("perro: diccionarios de ataque cargados"); }
            if (!_loaded && Game.GameTime - _requestedAt > LoadMs)
            {
                _failed = true;
                Breadcrumb.Step("perro: ataque sin animación (diccionarios no cargan)");
            }
            return Available = _loaded;
        }
    }
}
