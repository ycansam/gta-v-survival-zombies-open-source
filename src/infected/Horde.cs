using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;
using UltimoRefugio.Vehicles;

namespace UltimoRefugio.Infected
{
    /// <summary>Registro de infectados: altas, bajas, presas y ataques.</summary>
    internal sealed class Horde
    {
        private const float WakeRadius = 12f, ThinkRadius = 180f;
        // No todos a la vez: el resto camina hacia donde te vieron.
        private const int DayChasers = 16, NightChasers = 24, FarEvery = 4, Slices = 5;
        private const int DormantPercent = 50;
        private readonly Dictionary<int, InfectedPed> _members = new Dictionary<int, InfectedPed>();
        private readonly Factions _factions;
        private readonly NoiseSense _noise;
        private readonly Senses _senses;
        private readonly Attention _attention = new Attention();
        private readonly VehicleDamage _damage;
        // Compartido: el respiro tras caer vale para toda la horda.
        private readonly Knockdown _knockdown = new Knockdown();
        private readonly Infection _infection = new Infection();
        private readonly HighGround _high = new HighGround();

        private readonly Tumbles _tumbles;

        private IReadOnlyList<Ped> _people;

        private const float HighNoise = 1.9f;
        private const int SentLogMs = 3000;
        private readonly HashSet<int> _sent = new HashSet<int>();
        private Vector3 _heardAt, _sentTo;
        private float _sentHigh;
        private int _nextSentLog;

        public HitReaction Reaction { get; } = new HitReaction();
        private readonly Census _census;
        private int _slice, _tick, _chasers, _packSecond, _packCount, _lastPack;

        public Horde(Factions factions, NoiseSense noise, VehicleDamage damage, Census census)
        {
            _damage = damage;
            _tumbles = new Tumbles();
            _factions = factions;
            _noise = noise;
            _senses = new Senses();
            _census = census;
        }

        public int Count => _members.Count;

        private const float ActiveRadius = 160f, Unload = 260f, UnloadAhead = 130f, Idle = 130f;

        /// <summary>Los que cuentan para el cupo: cerca del jugador o de hacia donde va.</summary>
        public int Active(Ped player, Vector3 focus) => _members.Values.Count(m => !m.IsGone && !m.Kind.IsBreeder
            && (m.Ped.Position.DistanceTo(player.Position) < ActiveRadius || m.Ped.Position.DistanceTo(focus) < ActiveRadius));

        public IEnumerable<InfectedPed> Members => _members.Values;

        public InfectedPed Add(Ped ped, InfectedKind kind = null, bool? dormant = null)
        {
            if (ped == null) return null;
            if (!_members.TryGetValue(ped.Handle, out var member))
                _members.Add(ped.Handle, member = new InfectedPed(ped, kind ?? InfectedKind.Pick(Spawn.Next(0, 100)), _factions.Infected, _damage, _knockdown, Reaction,
                    dormant ?? Spawn.Next(0, 100) < DormantPercent));
            return member;
        }

        /// <summary>Lo quita de la horda y del mundo.</summary>
        public void Remove(Ped ped)
        {
            _members.Remove(ped.Handle);
            if (ped.Exists()) ped.Delete();
        }

        public int CountNear(Vector3 center, float radius) =>
            _members.Values.Count(m => !m.IsGone && m.Ped.Position.DistanceTo(center) < radius);

        /// <param name="gunners">Artilleros que ahora mismo tienen a alguien en el punto de mira.</param>
        public void Update(Ped player, IReadOnlyList<Ped> survivors, IEnumerable<Ped> gunners)
        {
            foreach (var gunner in gunners)
            {
                _attention.Fired(gunner);
                _noise.Shots.Fired(gunner, _noise);
            }
            _people = survivors;
            Prune(player, Memory.Outlook.Focus(player));
        }

        private bool _driving;
        private Vector3 _carAt;

        // Al bajarse el jugador del coche, los que lo perseguían no saben dónde está: van al coche.
        private void DropFromCar(Ped player)
        {
            var ride = player.CurrentVehicle;
            if (ride != null)
            {
                _carAt = ride.Position;
                _driving = true;
                return;
            }
            if (!_driving) return;
            _driving = false;
            if (player.IsDead || SafeZones.Contains(player.Position)) return;
            int lost = 0;
            foreach (var member in _members.Values.Where(m => !m.IsGone && m.Target == player).ToList())
            {
                member.LoseTrack(_carAt);
                lost++;
            }
            if (lost > 0) Diagnostics.StuckLog.Add(_carAt, $"bajada del coche: {lost} infectados pierden el rastro y van al coche (ciegos 7 s)");
        }

        /// <summary>Piensa una quinta parte en cada llamada rápida, para no dar tirones.</summary>
        public void Think(Ped player)
        {
            if (_people == null) return;
            _slice = (_slice + 1) % Slices;
            if (_slice == 0) _tick++;
            bool night = Night.Is;
            int cap = night ? NightChasers : DayChasers;
            DropFromCar(player);
            var at = player.Position;
            _high.Follow(Game.GameTime, at.X, at.Y, at.Z, _noise.StrongPulseAt, !player.IsInVehicle());
            if (_noise.Blasts.TryTake(out Vector3 blast, out int when)) Attract(blast, when, night);
            LogSent();
            _chasers = _members.Values.Count(m => m.Target == player);
            var woken = new List<InfectedPed>();
            _attention.Count(_members.Values.Where(m => !m.IsGone));
            _attention.Listen(player, _people);
            foreach (var pair in _members)
            {
                var member = pair.Value;
                // Los identificadores van de 256 en 256.
                if ((pair.Key >> 8) % Slices != _slice || member.IsGone) continue;
                Think(member, player, _people, night, cap, woken);
                Scream(member);
            }
            // La oleada arranca cuando uno la descubre.
            foreach (var scout in woken) Rally(scout, player, cap);
        }

        // La última explosión: mientras dura, también acude quien aparece o se acerca dentro de su alcance.
        private Vector3 _blastAt;
        private int _blastWhen = -PursuitSettings.LureMs;

        private bool CatchBlast(InfectedPed member, bool night)
        {
            if (Game.GameTime >= _blastWhen + PursuitSettings.LureMs || member.Tether != null) return false;
            float reach = PursuitSettings.LureRadius * (night ? NoiseSettings.NightCarry : 1f) * StormCover.Hearing;
            if (member.Ped.Position.DistanceTo(_blastAt) > reach || !Acoustics.Carries(_blastAt, member.Ped.Position)) return false;
            member.Lure(_blastAt, _blastWhen);
            return true;
        }

        // Una explosión se oye lejos y los de alrededor dejan lo que hacían para ir.
        private void Attract(Vector3 at, int when, bool night)
        {
            _noise.Emit(at, NoiseSettings.Explosion * StormCover.Hearing, true);
            _blastAt = at;
            _blastWhen = when;
            float reach = PursuitSettings.LureRadius * (night ? NoiseSettings.NightCarry : 1f) * StormCover.Hearing;
            int lured = 0;
            foreach (var member in _members.Values.Where(m => !m.IsGone && m.Ped.Position.DistanceTo(at) <= reach
                         && Acoustics.Carries(at, m.Ped.Position)).ToList())
            {
                member.Lure(at, when);
                if (member.Lured) lured++;
            }
            Diagnostics.StuckLog.Trace($"explosión en ({at.X:0},{at.Y:0},{at.Z:0}): {lured} infectados van hacia ella");
        }

        // Ha renunciado a ir a por el jugador donde está.
        private bool Refused(InfectedPed member, Ped player) => Game.GameTime >= member.ProvokedUntil && !member.Gripping
            && (_high.Refuses(member.Ped.Position.Z, player.Position.Z) || member.Bored(player, _noise.StrongPulseAt));

        private void Think(InfectedPed member, Ped player, IReadOnlyList<Ped> survivors, bool night, int cap, List<InfectedPed> woken)
        {
            if (member.Tether != null && member.Tether.Recalls(member, player)) return;
            bool calm = member.Target == null, hurt = member.HurtBy(player);
            if (hurt) member.ProvokedUntil = Game.GameTime + ProvokedMs;
            // La explosión manda sobre todo: ni los pasos ni los tiros del jugador le quitan el interés.
            if (member.Lured || CatchBlast(member, night)) { member.FollowLure(); return; }
            if (hurt) member.Provoke();
            member.RenewSiege(_noise.StrongPulseAt);
            bool refused = !hurt && Refused(member, player);
            if (refused && member.Target == player)
            {
                member.Abandon(player.Position);
                _attention.Switch(player, null);
                return;
            }
            if (!hurt && Divert(member, player, night)) return;
            // Lejos y tranquilo: piensa cada 2 s.
            if (calm && !hurt && !member.Curious && member.Ped.Position.DistanceTo(player.Position) > ThinkRadius
                && (((member.Ped.Handle >> 8) + _tick) & (FarEvery - 1)) != 0)
            {
                // Solo se espacia la vista de los lejanos (ahorro); el oído está siempre atento.
                bool loud = Listen(member, player, refused);
                member.Update(null);
                if (loud) Sent(member);
                return;
            }
            float playerReach = hurt ? float.MaxValue : refused ? 0f : member.Dull ? PursuitSettings.DullReach : float.MaxValue;
            var prey = _senses.Prey(member, player, survivors, _attention, playerReach, out bool quiet);
            if (calm && hurt)
            {
                // Un tiro directo siempre despierta; de lejos va hacia donde estabas.
                if (member.Ped.Position.DistanceTo(player.Position) <= Leash.Reach(player, night) && !SafeZones.Contains(player.Position))
                {
                    prey = player;
                    quiet = false;
                    member.Trail.Mark(player);
                }
                else
                {
                    member.Investigate(player.Position, true);
                    prey = null;
                }
            }
            else if (calm && prey == player && !quiet && _chasers >= cap)
            {
                member.Investigate(player.Position, false);
                prey = null;
            }
            if (calm && prey == player) _chasers++;
            bool called = calm && prey == null && Listen(member, player, refused);
            var before = member.Target;
            member.Update(prey);
            WatchHeight(member, player);
            if (called) Sent(member);
            _attention.Switch(before, member.Target);
            Call(member, player);
            if (calm && member.Target != null && !quiet) woken.Add(member);
        }

        // Si nadie puede subir hasta el jugador, la horda deja ese sitio; si alguien llega, sigue yendo.
        private void WatchHeight(InfectedPed member, Ped player)
        {
            var at = player.Position;
            var own = member.Ped.Position;
            if (member.Target == player && !player.IsInVehicle() && own.DistanceTo2D(at) < PursuitSettings.ReachedFlat
                && (member.Gripping || System.Math.Abs(at.Z - own.Z) <= PursuitSettings.Level || Game.GameTime - member.ClimbedAt < 1000))
                _high.Reached(Game.GameTime);
            if (member.TakeSurrender() && at.Z - own.Z > PursuitSettings.Rise) _high.Declare(Game.GameTime, at.X, at.Y, at.Z);
        }

        private const float OnTop = 4f;
        private const int ProvokedMs = 10000;

        // Hay un tiroteo ajeno y el jugador no dispara: van a por los tiradores salvo que lo tengan encima.
        private bool Divert(InfectedPed member, Ped player, bool night)
        {
            var current = member.Target;
            var shooter = _noise.Shots.Nearest(member.Ped.Position, night, current);
            if (shooter == null || Game.GameTime < member.ProvokedUntil || _attention.Shooting(player)
                || member.Ped.Position.DistanceTo(player.Position) <= OnTop) return false;
            // Si ya está zarpando a otro, no lo suelta.
            if (current != null && current != player && current != shooter && current.Exists() && !current.IsDead
                && member.Ped.Position.DistanceTo(current.Position) <= OnTop) return false;
            if (member.Ped.Position.DistanceTo(shooter.Position) <= Leash.Reach(shooter, night))
            {
                member.Trail.Mark(shooter);
                member.Update(shooter);
                _attention.Switch(current, member.Target);
                Call(member, player);
                return true;
            }
            if (current != null)
            {
                member.Update(null);
                _attention.Switch(current, null);
            }
            member.Investigate(shooter.Position, true, true);
            member.Update(null);
            return true;
        }

        /// <summary>Oye los ruidos que le llegan y va a mirar de dónde vienen; no sabe dónde estás con exactitud.</summary>
        /// <returns>Verdadero si ha salido hacia un ruido fuerte del jugador.</returns>
        private bool Listen(InfectedPed member, Ped player, bool refused)
        {
            if (member.Lured || member.Target != null || !_noise.Heard(member.Ped.Position, member.Trail.Blind, out var heard, out bool urgent, out bool strong, out bool pack)) return false;
            // Aburrido de tenerte arriba: lo que suena donde tú estás sin ruido nuevo ya no le interesa.
            if (refused && heard.DistanceTo2D(player.Position) < 20f) return false;
            // Llamada de grupo: un infectado que golpea guía a los demás hasta donde está (el atacante más cercano, no un punto fijo).
            if (pack)
            {
                member.Investigate(Spawn.Around(heard, 0f, 1.5f), true, true);
                return false;
            }
            // Un ruido fuerte del jugador sin verlo (paredes, otro lado del edificio): va al origen con prisa y casi sin error.
            if (strong && (heard.Z - member.Ped.Position.Z > HighNoise
                || !Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, member.Ped, player, 17)))
            {
                member.Investigate(Spawn.Around(heard, 0f, 1.5f), true, true);
                _heardAt = heard;
                return true;
            }
            // Cuanto más lejos, más error.
            float far = member.Ped.Position.DistanceTo(heard);
            member.Investigate(Spawn.Around(heard, 0f, System.Math.Min(3.5f, far * 0.2f)), urgent);
            return false;
        }

        private void Sent(InfectedPed member)
        {
            if (_sent.Count == 0) _nextSentLog = Game.GameTime + SentLogMs;
            _sent.Add(member.Ped.Handle);
            _sentTo = member.Bound;
            _sentHigh = _heardAt.Z - member.Ped.Position.Z;
        }

        // Una línea por tanda, con todos los que ha movido el ruido en esos segundos.
        private void LogSent()
        {
            if (_sent.Count == 0 || Game.GameTime < _nextSentLog) return;
            Diagnostics.StuckLog.Trace($"ruido fuerte oído en ({_heardAt.X:0},{_heardAt.Y:0},{_heardAt.Z:0}), altura {_sentHigh:0.0} m sobre el oyente, destino ({_sentTo.X:0},{_sentTo.Y:0},{_sentTo.Z:0}), enviados {_sent.Count}, oído x{StormCover.Hearing:0.00}");
            _sent.Clear();
        }

        /// <summary>Quien golpea a su presa avisa a los demás cada 0,7 s; con tope por segundo y solo cerca del jugador.</summary>
        private void Call(InfectedPed member, Ped player)
        {
            var target = member.Target;
            if (target == null || Game.GameTime < member.NextPackAt || !member.Ped.Exists() || !target.Exists() || Blindly(member)) return;
            if (member.Ped.Position.DistanceTo(player.Position) > NoiseSettings.PackSwarmRange) return;
            var car = target.CurrentVehicle;
            // Si el coche se aleja deprisa pierden el rastro como siempre: no hay llamada.
            if (car != null && car.Speed > NoiseSettings.PackMaxSpeed) return;
            var prey = car != null ? car.Position : target.Position;
            if (member.Ped.Position.DistanceTo(prey) > NoiseSettings.PackAttackRange) return;
            int now = Game.GameTime;
            if (now / 1000 != _packSecond) { _packSecond = now / 1000; _packCount = 0; }
            if (_packCount >= NoiseSettings.PackMaxPerSecond) return;
            _packCount++;
            member.NextPackAt = now + NoiseSettings.PackEveryMs;
            if (now - _lastPack > NoiseSettings.PackSilenceMs) Diagnostics.Breadcrumb.Step("infectado: llamada de grupo");
            _lastPack = now;
            _noise.Emit(member.Ped.Position, NoiseSettings.PackCall, true, false, true);
        }

        // Quien no puede alcanzarla o ya no la ve no llama a nadie.
        private static bool Blindly(InfectedPed member) => member.Unreachable
            || member.Target != null && !member.Target.IsInVehicle() && member.Trail.Hidden;

        // Grita desde donde está: no avisa a todo el mapa.
        private void Scream(InfectedPed member)
        {
            if (!member.Kind.Screams || member.Target == null || Game.GameTime < member.NextScreamAt || Blindly(member)) return;
            member.NextScreamAt = Game.GameTime + NoiseSettings.ScreamCooldownMs;
            _noise.Emit(member.Ped.Position, NoiseSettings.Scream, true);
            member.JustAttacked = true;
        }

        private void Rally(InfectedPed scout, Ped player, int cap)
        {
            if (scout.Target == null || scout.Ped.Position.DistanceTo(player.Position) > NoiseSettings.PackSwarmRange) return;
            foreach (var other in _members.Values.Where(m => m.Target == null && !m.IsGone && !m.Lured && !m.Dull
                         && m.Ped.Position.DistanceTo(scout.Ped.Position) < NoiseSettings.PackRallyRadius
                         && Acoustics.Carries(scout.Ped.Position, m.Ped.Position)).ToList())
            {
                if (scout.Target == player && Refused(other, player)) continue;
                // De 12 a 35 m no ven al descubridor: van a toda prisa hacia él (la llamada de grupo los guía el resto del camino).
                if (other.Ped.Position.DistanceTo(scout.Ped.Position) >= WakeRadius)
                {
                    other.Investigate(scout.Ped.Position, true, true);
                    continue;
                }
                if (scout.Target == player && _chasers >= cap)
                {
                    other.Investigate(scout.Ped.Position, true);
                    continue;
                }
                if (scout.Target == player) _chasers++;
                other.Wake(scout.Target);
            }
        }

        public void Fight()
        {
            foreach (var member in _members.Values.ToList())
            {
                member.Fight();
                if (member.TakeKill() is Ped victim) _infection.Bite(victim);
            }
            AlertedSet.Maintain(_members.Values);
            _infection.Update(this);
            _tumbles.Update(_members.Values, _people);
        }

        public void Clear()
        {
            foreach (var member in _members.Values) member.Delete();
            _members.Clear();
            _high.Clear();
        }

        /// <summary>Guarda en el censo a los tranquilos más lejanos que no se ven, para dejar sitio.</summary>
        // Yendo rápido en coche, lo que queda atrás ya no hace falta aunque esté cerca: libera el cupo para lo que viene por delante.
        private static Vector3 Heading(Ped player) =>
            player.CurrentVehicle is Vehicle car && car.Speed > BehindSpeed ? new Vector3(car.Velocity.X, car.Velocity.Y, 0f).Normalized : Vector3.Zero;

        private static bool Behind(InfectedPed member, Vector3 player, Vector3 heading)
        {
            if (heading == Vector3.Zero) return false;
            var way = member.Ped.Position - player;
            way.Z = 0f;
            float distance = way.Length();
            return distance > BehindMin && Vector3.Dot(heading, way * (1f / distance)) < -0.15f;
        }

        private const float BehindSpeed = 8f, BehindMin = 45f;

        public void StowFarthest(Ped playerPed, float farther, int count)
        {
            var player = playerPed.Position;
            var heading = Heading(playerPed);
            float from = System.Math.Max(Idle, farther);
            foreach (var pair in _members.Where(p => !p.Value.IsGone && !p.Value.Kind.IsBreeder && !p.Value.Nested && p.Value.Target == null && Unseen(p.Value) && !Chasing(p.Value, playerPed)
                             && (p.Value.Ped.Position.DistanceTo(player) > from || Behind(p.Value, player, heading)))
                         .OrderByDescending(p => Behind(p.Value, player, heading) ? 1 : 0)
                         .ThenByDescending(p => p.Value.Ped.Position.DistanceTo(player)).Take(count).ToList())
            {
                Stow(pair.Value, "cupo", playerPed);
                _members.Remove(pair.Key);
            }
        }

        private static bool Unseen(InfectedPed member) => !member.Ped.IsOnScreen && Game.GameTime - member.SeenAt > 4000;

        // Te persigue aunque ya no te tenga fijado (zona segura, coche rápido o te alejas): sigue viniendo.
        private const float NeverNear = 80f, ChaseFar = 180f;
        private const int ChaseMemoryMs = 60000;

        private static bool Chasing(InfectedPed member, Ped player)
        {
            if (member.Target == player) return true;
            float distance = member.Ped.Position.DistanceTo(player.Position);
            return distance < NeverNear || distance < ChaseFar && Game.GameTime - member.ChasedAt < ChaseMemoryMs;
        }

        private void Stow(InfectedPed member, string reason, Ped player)
        {
            Diagnostics.Removals.Log(reason, member.Ped, Chasing(member, player));
            _census.Store(member);
            member.Delete();
        }

        // Lo que queda lejos pierde el cuerpo pero se apunta donde estaba.
        private void Prune(Ped player, Vector3 focus)
        {
            var heading = Heading(player);
            foreach (var pair in _members.ToList())
            {
                var member = pair.Value;
                if (member.IsGone)
                {
                    if (member.Ped.Exists())
                    {
                        _census.Died(member.Ped);
                        Headburst.Try(member.Ped);
                    }
                    else
                    {
                        _census.Lost(pair.Key);
                        Diagnostics.StuckLog.Trace($"infectado {pair.Key}: retirado sin pasar por la horda");
                    }
                    Leftovers.Keep(member.Ped);
                }
                else
                {
                    if (member.Ped.IsOnScreen) member.SeenAt = Game.GameTime;
                    if (member.Target == player) member.ChasedAt = Game.GameTime;
                    // Los criadores los pone y los quita su nido.
                    if (member.Kind.IsBreeder) continue;
                    // La cría de un nido activo solo se retira dentro de un refugio.
                    if (member.Nested && !SafeZones.Contains(member.Ped.Position)) continue;
                    bool forgotten = Unseen(member) && !Chasing(member, player);
                    var at = member.Ped.Position;
                    float d = at.DistanceTo(player.Position);
                    if (member.Target == null && forgotten && Behind(member, player.Position, heading)) Stow(member, "atras", player);
                    else if (d > Unload && at.DistanceTo(focus) > UnloadAhead && (forgotten || d > 330f)) Stow(member, "lejos", player);
                    // Dentro de un refugio se retiran cuando dejan de verse y de perseguir; fuera del muro se quedan.
                    else if (SafeZones.Contains(at) && forgotten && d > 15f) Stow(member, "zona-segura", player);
                    else continue;
                }
                _members.Remove(pair.Key);
            }
        }
    }
}
