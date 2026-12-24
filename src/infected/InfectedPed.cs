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
        private readonly VehicleDamage _damage;
        private readonly Knockdown _knockdown;
        private readonly HitReaction _reaction;
        private const int StaggerMs = 900;
        private readonly ZombieLook _look;
        private bool _hidden, _homeward, _direct, _wander;
        private const float WanderRadius = 9f;
        private const float DirectRange = 10f, RepathDistance = 3f;
        private Vector3 _goal;
        private readonly Idle _idle;
        private bool _ordered;
        private readonly Curiosity _curiosity = new Curiosity();
        private bool _wasCurious;
        private readonly Perch _perch = new Perch();
        private readonly ClimbWatch _climb = new ClimbWatch();
        private readonly Stamina _stamina;
        private bool _tired, _surrendered, _lureRoaming;
        private int _grippedAt = -100000, _lureUntil, _dullUntil, _lureRetry, _lureRoamAt;
        private Vector3 _lureAt, _lureSpot;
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
            Trail.Home = ped.Position;
            _reaction = reaction;
            _knockdown = knockdown;
            _damage = damage;
            Ped = ped;
            Kind = kind;
            _look = new ZombieLook(kind.IsBreeder ? BreederSettings.Walk : null);
            // Los identificadores van de 256 en 256.
            _stamina = new Stamina((ped.Handle >> 8) % 6 * PursuitSettings.TireSpreadMs / 5);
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
        /// <summary>Id propio con el que se guarda.</summary>
        public string Id { get; set; } = UltimoRefugio.Saves.PersistentId.New('z');
        public InfectedKind Kind { get; }
        public Ped Target { get; private set; }
        /// <summary>Puesto del que no se aleja; nulo en los que van libres.</summary>
        public Tether Tether { get; set; }
        /// <summary>De la cría de un nido activo: ni el cupo ni la distancia se lo llevan.</summary>
        public bool Nested { get; set; }
        /// <summary>Lo recrea su propio sistema (campaña): el censo no lo guarda.</summary>
        public bool External { get; set; }

        /// <summary>Apunta para el guardado qué estaba haciendo.</summary>
        public void Describe(ref SleeperBody body)
        {
            var home = Trail.Home;
            body.HomeX = home.X; body.HomeY = home.Y; body.HomeZ = home.Z;
            body.Mood = Target != null && Target.Handle == Game.Player.Character.Handle ? SleeperMood.Chasing
                : Lured || Curious ? SleeperMood.Searching : _homeward ? SleeperMood.Returning : SleeperMood.Calm;
            var goal = body.Mood == SleeperMood.Chasing ? Trail.LastKnown : Lured ? _lureAt : _curiosity.Spot;
            body.GoalX = goal.X; body.GoalY = goal.Y; body.GoalZ = goal.Z;
        }

        /// <summary>Rumbo, vida y ánimo que tenía al guardar.</summary>
        public void Restore(SleeperBody body, Ped player)
        {
            var home = new Vector3(body.HomeX, body.HomeY, body.HomeZ);
            if (home != Vector3.Zero) Trail.Home = home;
            Resume(body, player);
            Ped.Heading = body.Heading;
            if (body.MaxHealth > 0) Ped.MaxHealth = body.MaxHealth;
            if (body.Health <= 0) return;
            Ped.Health = body.Health;
            _lastHealth = body.Health;
        }

        private void Resume(SleeperBody body, Ped player)
        {
            var goal = new Vector3(body.GoalX, body.GoalY, body.GoalZ);
            if (body.Mood == SleeperMood.Chasing) Wake(player);
            else if (body.Mood == SleeperMood.Searching && goal != Vector3.Zero) Investigate(goal, true);
            else if (body.Mood == SleeperMood.Returning) GoHome();
        }

        /// <summary>Última vez (Game.GameTime) que se le vio en pantalla.</summary>
        public int SeenAt { get; set; } = -100000;
        /// <summary>Última vez que perseguía al jugador.</summary>
        public int ChasedAt { get; set; } = -100000;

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
        public Vector3 Bound => _curiosity.Destination;
        public int NextScreamAt { get; set; }
        public int NextVoiceAt { get; set; }
        public int NextPackAt { get; set; }
        public bool JustAttacked { get; set; }
        /// <summary>El jugador le ha dado: durante un rato no se deja llevar por tiroteos ajenos.</summary>
        public int ProvokedUntil { get; set; }

        private int _gaveUpAt;
        private Vector3 _gaveUpSpot;

        /// <summary>Un ruido nuevo del jugador mientras está debajo: vuelve a contar.</summary>
        public void RenewSiege(int noiseAt) => _climb.Noise(noiseAt);

        public bool Searching => _curiosity.Searching;
        /// <summary>Atraído por una explosión: no atiende a nada más.</summary>
        public bool Lured => _lureUntil != 0;
        /// <summary>Recién salido del señuelo: solo atiende al jugador muy cerca.</summary>
        public bool Dull => Game.GameTime < _dullUntil;
        /// <summary>Lo tiene al alcance de la mano.</summary>
        public bool Gripping => Game.GameTime - _grippedAt < 1000;
        /// <summary>Lleva un rato sin poder acercarse a su presa por la altura.</summary>
        public bool Unreachable => _climb.StuckMs(Game.GameTime) >= PursuitSettings.TryRouteMs;
        public int ClimbedAt => _climb.ProgressedAt;

        /// <summary>Acaba de rendirse por no poder alcanzar al jugador; se entrega una sola vez.</summary>
        public bool TakeSurrender()
        {
            bool surrendered = _surrendered;
            _surrendered = false;
            return surrendered;
        }

        /// <summary>El jugador le ha dado: olvida que se había aburrido.</summary>
        public void Provoke()
        {
            _gaveUpAt = 0;
            _climb.Reset();
            _dullUntil = 0;
        }

        /// <summary>Ya se aburrió de él: no vuelve a fijarlo mientras siga arriba en el mismo sitio y callado.</summary>
        public bool Bored(Ped player, int noiseAt)
        {
            if (_gaveUpAt == 0) return false;
            var at = player.Position;
            if (Game.GameTime - _gaveUpAt > PursuitSettings.RefuseMs || noiseAt > _gaveUpAt
                || at.DistanceTo2D(_gaveUpSpot) > PursuitSettings.BoredRadius || at.Z < _gaveUpSpot.Z - PursuitSettings.RefuseDrop
                || System.Math.Abs(at.Z - Ped.Position.Z) <= PursuitSettings.Rise || Gripping) _gaveUpAt = 0;
            return _gaveUpAt != 0;
        }

        private void GiveUp(Vector3 spot)
        {
            Target = null;
            _gaveUpAt = Game.GameTime;
            _gaveUpSpot = spot;
            _perch.Reset();
            _curiosity.Stop();
            _ordered = true;
            _night = Night.Is;
            _toVehicle = _hidden = _direct = _wander = _wasCurious = false;
            _climb.Reset();
            Ped.Task.ClearAll();
            GoHome();
            Diagnostics.StuckLog.Trace($"infectado {Ped.Handle}: se aburre del sitio en alto y vuelve a su origen ({Ped.Position.DistanceTo(Trail.Home):0} m)");
        }

        /// <summary>Vuelve corriendo a su sitio; si queda demasiado lejos, se asienta donde está.</summary>
        private void GoHome()
        {
            _homeward = true;
            if (Ped.Position.DistanceTo(Trail.Home) > PursuitSettings.ReturnMax) Trail.Home = Ped.Position;
            if (!Kind.IsBreeder) Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, Ped, 0.3f);
            _idle.Return(Ped, Trail.Home, Kind.IsBreeder ? Kind.Speed : PursuitSettings.ReturnSpeed);
        }

        public void Abandon(Vector3 spot)
        {
            if (!IsGone) GiveUp(spot);
        }

        /// <summary>Una explosión cercana: deja lo que hacía y corre hacia ella.</summary>
        public void Lure(Vector3 at, int when)
        {
            if (IsGone || Tether != null) return;
            Target = null;
            _curiosity.Stop();
            _perch.Reset();
            _climb.Reset();
            _idle.Reset();
            Trail.SeenAt = Trail.HeardAt = 0;
            _hitAt = 0;
            _ordered = true;
            _night = Night.Is;
            _wasCurious = _hidden = _direct = _wander = _toVehicle = _lureRoaming = false;
            _lureUntil = when + PursuitSettings.LureMs;
            _lureAt = at;
            // Cada uno a su hueco alrededor.
            double angle = (Ped.Handle * 137 % 360) * System.Math.PI / 180.0;
            _lureSpot = Reachable.Below(Around(PursuitSettings.LureRingMin, PursuitSettings.LureRingMax, angle), Ped.Position);
            Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, Ped, 0.3f);
            HeadToLure();
        }

        private void HeadToLure()
        {
            _lureRetry = Game.GameTime + 1000;
            float speed = _lureRoaming ? PursuitSettings.RoamSpeed : 3f;
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, Ped, _lureSpot.X, _lureSpot.Y, _lureSpot.Z, speed, -1, 1.5f, 0, 0f);
        }

        private void Roam()
        {
            _lureRoaming = true;
            _lureRoamAt = Game.GameTime + PursuitSettings.RoamMs + Ped.Handle % 1500;
            _lureSpot = Reachable.Below(Around(PursuitSettings.RoamMin, PursuitSettings.RoamMax, Spawn.Range(0f, 6.283f)), Ped.Position);
            HeadToLure();
        }

        private Vector3 Around(float min, float max, double angle) =>
            _lureAt + new Vector3((float)System.Math.Cos(angle), (float)System.Math.Sin(angle), 0f) * Spawn.Range(min, max);

        public void FollowLure()
        {
            if (Game.GameTime >= _lureUntil) { EndLure(); return; }
            // Llegan corriendo y después rondan la zona: nunca se quedan plantados.
            bool arrived = Ped.Position.DistanceTo(_lureSpot) < 3f;
            if (arrived || _lureRoaming && Game.GameTime >= _lureRoamAt) Roam();
            else if (Ped.Speed < 0.3f && Game.GameTime >= _lureRetry) HeadToLure();
        }

        public void EndLure()
        {
            _lureUntil = 0;
            _dullUntil = Game.GameTime + PursuitSettings.DullMs;
            _night = Night.Is;
            GoHome();
        }

        /// <summary>Lo que sabe de su presa: dónde la vio por última vez.</summary>
        public Trail Trail { get; } = new Trail();
        public bool IsGone => !Ped.Exists() || Ped.IsDead;

        /// <summary>Órdenes de movimiento y aspecto; llamada lenta.</summary>
        public void Update(Ped target)
        {
            // Dar órdenes con un cuerpo que ya no está cierra el juego sin avisar.
            if (!Ped.Exists() || Ped.IsDead) return;
            if (target != null && (!target.Exists() || target.IsDead)) target = null;
            if (Target != null && !Target.Exists()) Target = null;
            _look.Apply(Ped);
            bool changed = (target?.Handle ?? 0) != (Target?.Handle ?? 0);
            // También se reordena cuando la presa sube o baja de un vehículo.
            var vehicle = target?.CurrentVehicle;
            bool night = Night.Is;
            bool wander = vehicle != null && VehicleConcealment.Shielded(target, Ped.Handle);
            // Si hace un momento que no ve a su presa (el jugador), va a donde la vio por última vez, no a donde está ahora.
            bool hidden = target != null && target.Handle == Trail.For && vehicle == null && Trail.Hidden && !Perch.Above(Ped, target);
            bool moved = hidden && Trail.LastKnown.DistanceTo(_goal) > Trail.Repath;
            if (hidden && !_hidden && target.Handle == Game.Player.Character.Handle) Diagnostics.StuckLog.Add(Ped.Position, $"infectado {Ped.Handle}: te pierde de vista, va a la última posición ({Trail.LastKnown.DistanceTo(target.Position):0} m de ti)");
            if (target != null && vehicle == null)
            {
                _climb.Update(Game.GameTime, Ped.Position.Z, target.Position.Z, Ped.Position.DistanceTo2D(target.Position), Ped.Speed, Gripping);
                if (target.Handle == Game.Player.Character.Handle && _climb.StuckMs(Game.GameTime) >= PursuitSettings.UnreachableMs)
                {
                    _surrendered = true;
                    GiveUp(target.Position);
                    return;
                }
                if (_perch.Stuck(Ped, target, Unreachable))
                {
                    Besiege(target, night);
                    return;
                }
            }
            if (target == null) _perch.Reset();
            bool tired = target != null && vehicle == null
                && _stamina.Update(Game.GameTime, Ped.Speed > 2.5f, Ped.Position.DistanceTo(target.Position));
            // Solo va directo a la presa si no hay pared entre los dos; si la hay, sigue el navmesh.
            bool direct = target != null && vehicle == null && !hidden
                && Ped.Position.DistanceTo(target.Position) < DirectRange && !Walls.Between(Ped.Position, target.Position, Ped);
            bool repath = target != null && vehicle == null && !hidden && !direct && target.Position.DistanceTo(_goal) > RepathDistance;
            if (_ordered && !changed && _toVehicle == (vehicle != null) && _night == night && _hidden == hidden && !moved
                && _direct == direct && !repath && _wander == wander && _tired == tired)
            {
                if (target == null) Calm();
                return;
            }
            _night = night;
            // De noche hasta los caminantes aprietan el paso.
            float speed = _idle.Dormant ? 3f : night ? System.Math.Min(3f, Kind.Speed * 1.8f) : Kind.Speed;
            if (tired) speed = System.Math.Min(speed, PursuitSettings.TiredSpeed);
            _tired = tired;
            _toVehicle = vehicle != null;
            _hidden = hidden;
            _wander = wander;
            _direct = direct;
            _ordered = true;
            var lost = Target;
            Target = target;
            if (target != null) _curiosity.Stop();
            // Los que esperaban sueltan el arrastre para poder correr.
            if (target != null && _idle.Dormant) Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, Ped, 0.3f);
            // Quien volvía corriendo recupera su andar al cambiar de presa.
            if (changed && !_idle.Dormant) _look.Drag(Ped);
            if (target == null)
            {
                Ped.Task.ClearAll();
                _idle.Reset();
                _curiosity.Reorder();
                // Al perder la presa va a mirar donde estaba; ya no sabe dónde está.
                if (lost != null && lost.Exists())
                {
                    // Solo sabe dónde la vio por última vez, no dónde está ahora.
                    var at = lost.Handle == Trail.For ? Trail.LastKnown : lost.Position;
                    _curiosity.Start(at, true, false, true);
                    if (_idle.Dormant) Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, Ped, 0.3f);
                    _homeward = true;
                    if (lost.Handle == Game.Player.Character.Handle) Diagnostics.StuckLog.Add(Ped.Position, $"infectado {Ped.Handle}: pierde el rastro, ronda la última posición ({at.DistanceTo(lost.Position):0} m de ti)");
                }
                // Una reorden (p. ej. al anochecer) no le corta la vuelta a casa.
                else if (_homeward && !_curiosity.Active) GoHome();
                Calm();
            }
            else if (hidden)
            {
                _goal = Trail.LastKnown;
                Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, Ped, _goal.X, _goal.Y, _goal.Z, speed, -1, 1.5f, 0, 0f);
            }
            else if (wander) Function.Call(Hash.TASK_WANDER_IN_AREA, Ped, vehicle.Position.X, vehicle.Position.Y, vehicle.Position.Z, WanderRadius, 1f, 2f);
            else if (vehicle != null) VehicleAssault.Surround(Ped, vehicle, speed);
            else if (direct) Function.Call(Hash.TASK_GO_TO_ENTITY, Ped, target, -1, 0.6f, speed, 1073741824f, 0);
            else
            {
                _goal = target.Position;
                Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, Ped, _goal.X, _goal.Y, _goal.Z, speed, -1, 0.6f, 0, 0f);
            }
        }

        public void Reorder() => _ordered = false;

        /// <summary>Lo deja todo y vuelve a ese punto.</summary>
        public void Retreat(Vector3 to)
        {
            if (IsGone) return;
            _look.Apply(Ped);
            Target = null;
            _ordered = false;
            _homeward = false;
            _climb.Reset();
            _perch.Reset();
            _curiosity.Stop();
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, Ped, to.X, to.Y, to.Z, Kind.Speed, -1, 3f, 0, 0f);
        }

        private const int BlindMs = 7000;

        /// <summary>El jugador se ha bajado del coche: no sabe dónde está; va al coche, ronda un rato y vuelve a su sitio.</summary>
        public void LoseTrack(Vector3 car)
        {
            Target = null;
            _ordered = true;
            _perch.Reset();
            Ped.Task.ClearAll();
            _idle.Reset();
            _curiosity.Reorder();
            _curiosity.Start(car, true, false, true);
            if (_idle.Dormant) Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, Ped, 0.3f);
            Trail.Blindfold(BlindMs);
            _homeward = true;
        }

        private void Besiege(Ped target, bool night)
        {
            if (Target == null && _idle.Dormant) Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, Ped, 0.3f);
            Target = target;
            _night = night;
            _curiosity.Stop();
            // Al bajar la presa hay que darles de nuevo la orden normal.
            _ordered = false;
            if (!_perch.Mob(Ped, target, night ? 3f : 2f)) return;
            var swipe = ZombieLook.RandomAttack();
            ZombieLook.Play(Ped, swipe.Dict, swipe.Name, 1100, 0);
        }

        /// <summary>Ha oído o le ha llegado algo desde ese punto.</summary>
        public void Investigate(Vector3 at, bool hurry, bool loud = false)
        {
            if (IsGone || Target != null) return;
            if (hurry && _idle.Dormant && !_curiosity.Active) Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, Ped, 0.3f);
            _curiosity.Start(at, hurry, loud);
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
                if (_curiosity.High)
                {
                    GiveUp(_curiosity.Spot);
                    return;
                }
                if (_homeward)
                {
                    Diagnostics.StuckLog.Add(Ped.Position, $"infectado {Ped.Handle}: vuelve a su sitio ({Ped.Position.DistanceTo(Trail.Home):0} m)");
                    GoHome();
                }
            }
            if (_idle.Update(Ped) && _homeward)
            {
                _homeward = false;
                // Si no ha podido llegar, su sitio pasa a ser este.
                if (Ped.Position.DistanceTo(Trail.Home) > PursuitSettings.ReturnArrive) Trail.Home = Ped.Position;
                if (!Kind.IsBreeder) _look.Drag(Ped);
            }
        }

        /// <summary>Otro de su grupo ha visto algo.</summary>
        public void Wake(Ped target)
        {
            if (target != null) Trail.Mark(target);
            Update(target);
        }

        /// <summary>Ataque; llamada rápida.</summary>
        public void Fight()
        {
            if (IsGone || Target == null || !Target.Exists() || Target.IsDead) return;
            // Con el motor apagado o los cristales tintados no golpean al ocupante ni al coche.
            if (!VehicleConcealment.Attackable(Target, Ped.Handle)) { _hitAt = 0; return; }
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
            if (Target.CurrentVehicle == null) _grippedAt = Game.GameTime;
            if (_hitAt != 0 && Game.GameTime >= _hitAt)
            {
                _hitAt = 0;
                if (Lands()) Hit();
            }
            if (Game.GameTime < _nextAttack) return;
            _nextAttack = Game.GameTime + InfectedSettings.AttackCooldownMs + Spawn.Next(0, 500);
            _hitAt = Game.GameTime + InfectedSettings.HitDelayMs;
            Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, Ped, Target, 300);
            var attack = _swing = ZombieLook.RandomAttack();
            ZombieLook.Play(Ped, attack.Dict, attack.Name, 1100, 48);
            _ordered = false;
            JustAttacked = Spawn.Next(0, 2) == 0;
        }

        private bool Staggered()
        {
            bool struck = Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, Ped, Game.Player.Character, true);
            if (struck) Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, Ped);
            // A un criador los golpes no le cortan el zarpazo.
            return struck && !Kind.IsBreeder || Ped.IsRagdoll || Ped.IsGettingUp || Ped.IsBeingStunned;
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
                if (Target.Handle == Game.Player.Character.Handle) AlertedSet.Hit(this);
                // Si muere dentro, también se levanta.
                _bitten = Target;
                return;
            }
            // Dentro del campamento a un civil no llegan a matarlo; los militares se la juegan en todas partes.
            if (Target != Game.Player.Character && !Survivors.Outposts.IsSoldier(Target)
                && SafeZones.Contains(Target.Position)) return;
            // A los militares de las escoltas los infectados les hacen menos daño.
            if (Convoys.Escort.IsMember(Target)) damage = System.Math.Max(1, damage * 2 / 5);
            Bag.Clothing.ZombieHit.Apply(Target, damage);
            _bitten = Target;
            if (!_knockdown.Try(Target, Ped, Kind.KnockChance)) _reaction.React(Target, Ped, Kind.Damage);
            // Heridas a la vista: sangre y ropa rasgada en la víctima.
            if (Spawn.Next(0, 100) < 40)
                Function.Call(Hash.APPLY_PED_DAMAGE_PACK, Target, Wounds[Spawn.Next(0, Wounds.Length)], 0f, 0.5f);
        }
    }
}
