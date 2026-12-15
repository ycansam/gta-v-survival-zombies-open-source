using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;
using UltimoRefugio.Scenario;
using UltimoRefugio.Vehicles;

namespace UltimoRefugio.Infected
{
    /// <summary>Un infectado: se arrastra hacia su presa y la golpea sin esperar turno.</summary>
    internal sealed class InfectedPed
    {
        private static readonly string[] Wounds = { "BigHitByVehicle", "SCR_Torture", "Explosion_Med" };
        private const string Claws = "anim@ingame@melee@unarmed@streamed_variations_zombie";
        private const string Swipes = "anim@ingame@melee@unarmed@streamed_core_zombie";
        private static readonly (string Dict, string Name)[] Attacks =
        {
            (Claws, "heavy_punch_a_var_1"), (Claws, "heavy_punch_b_var_1"), (Claws, "heavy_punch_b_var_2"),
            (Claws, "heavy_punch_c_var_1"), (Swipes, "short_0_punch"), (Swipes, "walking_punch"),
        };

        private readonly VehicleDamage _damage;
        private readonly Knockdown _knockdown;
        private readonly HitReaction _reaction;
        private const int StaggerMs = 900;
        private bool _walkApplied;
        private readonly Idle _idle;
        private bool _ordered;
        private readonly Curiosity _curiosity = new Curiosity();
        private bool _wasCurious;
        private readonly Perch _perch = new Perch();
        private int _lastHealth;
        private bool _toVehicle;
        private bool _night;
        private int _nextAttack;
        private int _hitAt;
        private Ped _bitten;
        private (string Dict, string Name) _swing;

        public InfectedPed(Ped ped, InfectedKind kind, RelationshipGroup group, VehicleDamage damage, Knockdown knockdown, HitReaction reaction, bool dormant)
        {
            _idle = new Idle(dormant);
            _reaction = reaction;
            _knockdown = knockdown;
            _damage = damage;
            Ped = ped;
            Kind = kind;
            // Los brutos suenan graves y los gritones agudos.
            VoicePitch = kind.Screams ? 1.3f : kind.Health > 500 ? 0.65f : Spawn.Range(0.82f, 1.18f);
            ped.IsPersistent = true;
            ped.Task.ClearAllImmediately();
            ped.Heading = Spawn.Range(0f, 360f);
            ped.Weapons.RemoveAll();
            ped.BlockPermanentEvents = true;
            ped.RelationshipGroup = group;
            ped.MaxHealth = kind.Health;
            ped.Health = kind.Health;
            _lastHealth = kind.Health;
            // Que a lo lejos ya se les vea y no aparezcan de golpe.
            Function.Call(Hash.SET_ENTITY_LOD_DIST, ped, InfectedSettings.DrawDistance);
            Function.Call(Hash.SET_PED_LOD_MULTIPLIER, ped, InfectedSettings.LodMultiplier);
            Function.Call(Hash.STOP_PED_SPEAKING, ped, true);
            Function.Call(Hash.DISABLE_PED_PAIN_AUDIO, ped, true);
            Function.Call(Hash.STOP_CURRENT_PLAYING_AMBIENT_SPEECH, ped);
            Function.Call(Hash.APPLY_PED_DAMAGE_PACK, ped, Wounds[Spawn.Next(0, Wounds.Length)], 0f, 1f);
        }

        public Ped Ped { get; }
        public InfectedKind Kind { get; }
        public Ped Target { get; private set; }

        /// <summary>Víctima a la que acaba de matar; se entrega una sola vez.</summary>
        public Ped TakeKill()
        {
            if (_bitten == null || !_bitten.Exists() || !_bitten.IsDead) return null;
            var victim = _bitten;
            _bitten = null;
            return victim;
        }
        public float VoicePitch { get; }
        public bool Dormant => _idle.Dormant;
        public bool Curious => _curiosity.Active;
        public int NextScreamAt { get; set; }
        public int NextVoiceAt { get; set; }
        public bool JustAttacked { get; set; }
        public int SensedAt { get; set; }
        public bool IsGone => !Ped.Exists() || Ped.IsDead;

        /// <summary>Órdenes de movimiento y aspecto; llamada lenta.</summary>
        public void Update(Ped target)
        {
            // Dar órdenes con un cuerpo que ya no está cierra el juego sin avisar.
            if (!Ped.Exists() || Ped.IsDead) return;
            if (target != null && (!target.Exists() || target.IsDead)) target = null;
            if (Target != null && !Target.Exists()) Target = null;
            ApplyLook();
            bool changed = (target?.Handle ?? 0) != (Target?.Handle ?? 0);
            // También se reordena cuando la presa sube o baja de un vehículo.
            var vehicle = target?.CurrentVehicle;
            bool night = Night.Is;
            if (target != null && vehicle == null && _perch.Stuck(Ped, target))
            {
                Besiege(target, night);
                return;
            }
            if (target == null) _perch.Reset();
            if (_ordered && !changed && _toVehicle == (vehicle != null) && _night == night)
            {
                if (target == null) Calm();
                return;
            }
            _night = night;
            // De noche hasta los caminantes aprietan el paso.
            float speed = _idle.Dormant ? 3f : night ? System.Math.Min(3f, Kind.Speed * 1.8f) : Kind.Speed;
            _toVehicle = vehicle != null;
            _ordered = true;
            var lost = Target;
            Target = target;
            if (target != null) _curiosity.Stop();
            // Los que esperaban sueltan el arrastre para poder correr.
            if (target != null && _idle.Dormant) Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, Ped, 0.3f);
            if (target == null)
            {
                Ped.Task.ClearAll();
                _idle.Reset();
                _curiosity.Reorder();
                // Al perder la presa va a mirar donde estaba; ya no sabe dónde está.
                if (lost != null && lost.Exists()) _curiosity.Start(lost.Position, false);
                Calm();
            }
            else if (vehicle != null) VehicleAssault.Surround(Ped, vehicle, speed);
            else Function.Call(Hash.TASK_GO_TO_ENTITY, Ped, target, -1, 0.6f, speed, 1073741824f, 0);
        }

        public void Reorder() => _ordered = false;

        private void Besiege(Ped target, bool night)
        {
            if (Target == null && _idle.Dormant) Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, Ped, 0.3f);
            Target = target;
            _night = night;
            _curiosity.Stop();
            // Al bajar la presa hay que darles de nuevo la orden normal.
            _ordered = false;
            if (!_perch.Mob(Ped, target, night ? 3f : 2f)) return;
            var swipe = Attacks[Spawn.Next(0, Attacks.Length)];
            Play(swipe.Dict, swipe.Name, 1100, 0);
        }

        /// <summary>Ha oído o le ha llegado algo desde ese punto.</summary>
        public void Investigate(Vector3 at, bool hurry)
        {
            if (IsGone || Target != null) return;
            if (hurry && _idle.Dormant && !_curiosity.Active) Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, Ped, 0.3f);
            _curiosity.Start(at, hurry);
        }

        /// <summary>Le ha dado el jugador (a pie o con su coche) desde la última pasada.</summary>
        public bool HurtBy(Ped player)
        {
            if (!Ped.Exists()) return false;
            int health = Ped.Health;
            bool hurt = health < _lastHealth;
            _lastHealth = health;
            if (!hurt) return false;
            var car = player.CurrentVehicle;
            bool byPlayer = Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, Ped, player, true)
                || car != null && Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, Ped, car, true);
            Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, Ped);
            return byPlayer;
        }

        private void Calm()
        {
            if (_curiosity.Update(Ped, _curiosity.Hurry ? 3f : Kind.Speed >= 3f ? 2f : 1f))
            {
                _wasCurious = true;
                return;
            }
            if (_wasCurious)
            {
                _wasCurious = false;
                _idle.Reset();
            }
            _idle.Update(Ped);
        }

        /// <summary>Otro de su grupo ha visto algo.</summary>
        public void Wake(Ped target)
        {
            SensedAt = Game.GameTime;
            Update(target);
        }

        /// <summary>Ataque; llamada rápida.</summary>
        public void Fight()
        {
            if (IsGone || Target == null || !Target.Exists() || Target.IsDead) return;
            bool inReach = Target.CurrentVehicle is Vehicle car
                ? VehicleAssault.InReach(Ped, car)
                : Ped.Position.DistanceTo(Target.Position) <= InfectedSettings.AttackRange || Perch.Grabbable(Ped, Target);
            if (Staggered())
            {
                // Un golpe recibido corta el suyo: no hay daño sin un zarpazo que se vea.
                _hitAt = 0;
                _nextAttack = Game.GameTime + StaggerMs;
                return;
            }
            if (!inReach)
            {
                _hitAt = 0;
                return;
            }
            if (_hitAt != 0 && Game.GameTime >= _hitAt)
            {
                _hitAt = 0;
                if (Lands()) Hit();
            }
            if (Game.GameTime < _nextAttack) return;
            _nextAttack = Game.GameTime + InfectedSettings.AttackCooldownMs + Spawn.Next(0, 500);
            _hitAt = Game.GameTime + InfectedSettings.HitDelayMs;
            Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, Ped, Target, 300);
            var attack = _swing = Attacks[Spawn.Next(0, Attacks.Length)];
            Play(attack.Dict, attack.Name, 1100, 48);
            _ordered = false;
            JustAttacked = Spawn.Next(0, 2) == 0;
        }

        private bool Staggered()
        {
            bool struck = Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, Ped, Game.Player.Character, true);
            if (struck) Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, Ped);
            return struck || Ped.IsRagdoll || Ped.IsGettingUp || Ped.IsBeingStunned;
        }

        // Tiene que estar haciendo el gesto y, a pie, de cara a la víctima.
        private bool Lands()
        {
            if (!Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, Ped, _swing.Dict, _swing.Name, 3)) return false;
            if (Target.IsInVehicle()) return true;
            var direction = Target.Position - Ped.Position;
            direction.Z = 0f;
            direction.Normalize();
            return GTA.Math.Vector3.Dot(Ped.ForwardVector, direction) > 0.4f;
        }

        public void Release()
        {
            if (Ped.Exists()) Ped.MarkAsNoLongerNeeded();
        }

        public void Delete()
        {
            if (Ped.Exists()) Ped.Delete();
        }

        private void Hit()
        {
            int damage = _night ? Kind.Damage * 7 / 5 : Kind.Damage;
            if (Target.IsInVehicle())
            {
                _damage.Hit(Target.CurrentVehicle, Ped.Position, Target, damage);
                return;
            }
            // Dentro del campamento a un civil no llegan a matarlo; los militares se la juegan en todas partes.
            if (Target != Game.Player.Character && !Survivors.Outposts.IsSoldier(Target)
                && SafeZones.Contains(Target.Position)) return;
            Target.ApplyDamage(damage);
            _bitten = Target;
            if (!_knockdown.Try(Target, Ped, Kind.KnockChance)) _reaction.React(Target, Ped, Kind.Damage);
            // Heridas a la vista: sangre y ropa rasgada en la víctima.
            if (Spawn.Next(0, 100) < 40)
                Function.Call(Hash.APPLY_PED_DAMAGE_PACK, Target, Wounds[Spawn.Next(0, Wounds.Length)], 0f, 0.5f);
        }

        // Los recursos se cargan en diferido: se reintenta en cada llamada lenta.
        private void ApplyLook()
        {
            // Los ataques se precargan para que el primer golpe no salga en blanco.
            Function.Call(Hash.REQUEST_ANIM_DICT, Claws);
            Function.Call(Hash.REQUEST_ANIM_DICT, Swipes);
            if (_walkApplied) return;
            Function.Call(Hash.REQUEST_ANIM_SET, InfectedSettings.Walk);
            if (!Function.Call<bool>(Hash.HAS_ANIM_SET_LOADED, InfectedSettings.Walk)) return;
            Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, Ped, InfectedSettings.Walk, 1f);
            Function.Call(Hash.SET_FACIAL_IDLE_ANIM_OVERRIDE, Ped, "mood_normal_1", InfectedSettings.FaceDict);
            _walkApplied = true;
        }

        private void Play(string dict, string name, int duration, int flags)
        {
            Function.Call(Hash.REQUEST_ANIM_DICT, dict);
            if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict))
                Function.Call(Hash.TASK_PLAY_ANIM, Ped, dict, name, 4f, -4f, duration, flags, 0f, false, false, false);
        }
    }
}
