using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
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

        private readonly Tumbles _tumbles;

        private IReadOnlyList<Ped> _people;

        public HitReaction Reaction { get; } = new HitReaction();
        private readonly Census _census;
        private int _slice, _tick, _chasers;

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
        public int Active(Ped player, Vector3 focus) => _members.Values.Count(m => !m.IsGone
            && (m.Ped.Position.DistanceTo(player.Position) < ActiveRadius || m.Ped.Position.DistanceTo(focus) < ActiveRadius));

        public IEnumerable<InfectedPed> Members => _members.Values;

        public void Add(Ped ped, InfectedKind kind = null, bool? dormant = null)
        {
            if (ped != null && !_members.ContainsKey(ped.Handle))
                _members.Add(ped.Handle, new InfectedPed(ped, kind ?? InfectedKind.Pick(Spawn.Next(0, 100)), _factions.Infected, _damage, _knockdown, Reaction,
                    dormant ?? Spawn.Next(0, 100) < DormantPercent));
        }

        public int CountNear(Vector3 center, float radius) =>
            _members.Values.Count(m => !m.IsGone && m.Ped.Position.DistanceTo(center) < radius);

        /// <param name="gunners">Artilleros que ahora mismo tienen a alguien en el punto de mira.</param>
        public void Update(Ped player, IReadOnlyList<Ped> survivors, IEnumerable<Ped> gunners)
        {
            foreach (var gunner in gunners) _attention.Fired(gunner);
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

        private void Think(InfectedPed member, Ped player, IReadOnlyList<Ped> survivors, bool night, int cap, List<InfectedPed> woken)
        {
            bool calm = member.Target == null, hurt = member.HurtBy(player);
            // Lejos y tranquilo: piensa cada 2 s.
            if (calm && !hurt && !member.Curious && member.Ped.Position.DistanceTo(player.Position) > ThinkRadius
                && (((member.Ped.Handle >> 8) + _tick) & (FarEvery - 1)) != 0)
            {
                member.Update(null);
                return;
            }
            var prey = _senses.Prey(member, player, survivors, _attention, out bool quiet);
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
            if (calm && prey == null && _noise.Heard(member.Ped.Position, member.Trail.Blind, out var heard, out bool urgent))
            {
                // Oye de dónde viene, pero no con exactitud: cuanto más lejos, más error.
                float far = member.Ped.Position.DistanceTo(heard);
                member.Investigate(Spawn.Around(heard, 0f, System.Math.Min(3.5f, far * 0.2f)), urgent);
            }
            var before = member.Target;
            member.Update(prey);
            _attention.Switch(before, member.Target);
            if (calm && member.Target != null && !quiet) woken.Add(member);
        }

        // Grita desde donde está: no avisa a todo el mapa.
        private void Scream(InfectedPed member)
        {
            if (!member.Kind.Screams || member.Target == null || Game.GameTime < member.NextScreamAt) return;
            member.NextScreamAt = Game.GameTime + NoiseSettings.ScreamCooldownMs;
            _noise.Emit(member.Ped.Position, NoiseSettings.Scream, true);
            member.JustAttacked = true;
        }

        private void Rally(InfectedPed scout, Ped player, int cap)
        {
            if (scout.Target == null) return;
            foreach (var other in _members.Values.Where(m => m.Target == null && !m.IsGone
                         && m.Ped.Position.DistanceTo(scout.Ped.Position) < WakeRadius).ToList())
            {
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
            _infection.Update(this);
            _tumbles.Update(_members.Values, _people);
        }

        public void Clear()
        {
            foreach (var member in _members.Values) member.Delete();
            _members.Clear();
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
            foreach (var pair in _members.Where(p => !p.Value.IsGone && p.Value.Target == null && !p.Value.Ped.IsOnScreen
                             && (p.Value.Ped.Position.DistanceTo(player) > from || Behind(p.Value, player, heading)))
                         .OrderByDescending(p => Behind(p.Value, player, heading) ? 1 : 0)
                         .ThenByDescending(p => p.Value.Ped.Position.DistanceTo(player)).Take(count).ToList())
            {
                Stow(pair.Value);
                _members.Remove(pair.Key);
            }
        }

        private void Stow(InfectedPed member)
        {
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
                    else _census.Lost(pair.Key);
                    member.Release();
                }
                // Dentro de un refugio se retiran en cuanto no se les ve; fuera del muro se quedan.
                else if (member.Target == null && !member.Ped.IsOnScreen && Behind(member, player.Position, heading)) Stow(member);
                else if (member.Ped.Position.DistanceTo(player.Position) > Unload
                        && member.Ped.Position.DistanceTo(focus) > UnloadAhead
                    || SafeZones.Contains(member.Ped.Position) && !member.Ped.IsOnScreen) Stow(member);
                else continue;
                _members.Remove(pair.Key);
            }
        }
    }
}
