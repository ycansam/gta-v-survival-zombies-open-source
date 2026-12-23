using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Infected
{
    /// <summary>Ruidos recientes con su sitio y su alcance; quien los oye va a mirar, no sabe dónde estás.</summary>
    internal sealed class NoiseSense
    {
        private sealed class Noise
        {
            public Vector3 At;
            public float Radius;
            public int Until;
            public bool Urgent;
            /// <summary>Lo hace el jugador (no un tiroteo ajeno ni un grito).</summary>
            public bool Own;
            /// <summary>Llamada de grupo de un infectado que golpea: no es del jugador ni cuenta para el radar.</summary>
            public bool Pack;
        }

        private readonly List<Noise> _noises = new List<Noise>();
        private readonly Noise _steady = new Noise();
        private float _peak, _walk;
        private int _peakUntil, _lastCar, _nextMelee;
        private float _lastBody, _lastSpeed;

        public Gunfights Shots { get; } = new Gunfights();
        /// <summary>Último ruido suelto del jugador (tiro, golpe, claxon, choque).</summary>
        public int OwnPulseAt { get; private set; }

        /// <summary>Lo que hace sonar el jugador; llamada de cada fotograma.</summary>
        public void Listen(Ped player)
        {
            _noises.RemoveAll(n => Game.GameTime >= n.Until);
            Shots.Update(player, this);
            if (player.IsShooting)
            {
                float radius = Loudness.Of(player) * NoiseSettings.PlayerShotScale;
                if (radius > 0f) { Emit(player.Position, radius, true, true); Show(radius); }
            }
            else if (Game.GameTime >= _nextMelee && Loudness.IsMelee(player) && Function.Call<bool>(Hash.IS_PED_PERFORMING_MELEE_ACTION, player))
                Strike(player.Position, NoiseSettings.MeleeSwing);
            // Ruido continuo de coche (según la velocidad) o de carrera; andando casi no se oye y con sigilo nada.
            float steady = Presence.StepRadius(player);
            _steady.At = player.Position;
            _steady.Radius = steady * StormCover.Hearing;
            _steady.Until = steady >= 2f ? Game.GameTime + 200 : 0;
            _steady.Own = true;
            _walk = steady;
            var p = player.Position;
            // No hay coordenadas de la explosión: solo cuenta si es cerca y se sitúa en el jugador.
            if (Function.Call<bool>(Hash.IS_EXPLOSION_IN_SPHERE, -1, p.X, p.Y, p.Z, NoiseSettings.ExplosionWatch))
            {
                Emit(p, NoiseSettings.Explosion, true, true);
                Show(NoiseSettings.Explosion);
            }
            if (player.CurrentVehicle is Vehicle car) Drive(car);
            else _lastCar = 0;
        }

        private void Drive(Vehicle car)
        {
            if (Function.Call<bool>(Hash.IS_HORN_ACTIVE, car)) { Emit(car.Position, NoiseSettings.Horn, false, true); Show(NoiseSettings.Horn); }
            float body = car.BodyHealth;
            if (_lastCar == car.Handle && _lastSpeed > NoiseSettings.CrashSpeed && _lastBody - body >= NoiseSettings.CrashDent)
            {
                Emit(car.Position, NoiseSettings.Crash, false, true);
                Show(NoiseSettings.Crash);
            }
            _lastCar = car.Handle;
            _lastBody = body;
            _lastSpeed = car.Speed;
        }

        /// <summary>Un golpe del jugador (al aire o contra un infectado), con enfriamiento para no llenar la lista.</summary>
        public void Strike(Vector3 at, float radius)
        {
            if (Game.GameTime < _nextMelee) return;
            _nextMelee = Game.GameTime + NoiseSettings.MeleeCooldownMs;
            Emit(at, radius, false, true);
            Show(radius);
        }

        private void Show(float radius)
        {
            _peak = radius;
            _peakUntil = Game.GameTime + NoiseSettings.LingerMs;
        }

        /// <summary>Hasta dónde se oye ahora al jugador (para dibujarlo en el minimapa).</summary>
        public float Reach
        {
            get
            {
                float carry = Night.Is ? NoiseSettings.NightCarry : 1f;
                // El pulso (disparo, claxon) se entrega una sola vez: el radar lo ensancha y lo encoge solo.
                float pulse = _peak;
                _peak = 0f;
                return System.Math.Max(_walk, pulse) * carry * StormCover.Hearing;
            }
        }

        public void Emit(Vector3 at, float radius, bool urgent = false, bool own = false, bool pack = false)
        {
            // La lluvia tapa lo que hace el jugador, no los tiroteos ajenos ni los gritos.
            if (own) radius *= StormCover.Hearing;
            if (own && !pack) OwnPulseAt = Game.GameTime;
            int until = Game.GameTime + NoiseSettings.LingerMs;
            if (pack && _noises.Count(n => n.Pack) >= NoiseSettings.PackMaxNoises)
            {
                // Las llamadas de grupo no desplazan a los ruidos de verdad: si no caben, se funde con la más cercana.
                var near = _noises.Where(n => n.Pack).OrderBy(n => n.At.DistanceTo(at)).First();
                near.At = at;
                near.Until = until;
                return;
            }
            foreach (var noise in _noises)
            {
                if (noise.Pack != pack) continue;
                if (noise.At.DistanceTo(at) >= NoiseSettings.Merge) continue;
                noise.At = at;
                noise.Radius = System.Math.Max(noise.Radius, radius);
                noise.Until = until;
                noise.Urgent |= urgent;
                noise.Own |= own;
                return;
            }
            if (_noises.Count >= NoiseSettings.MaxNoises)
            {
                int old = _noises.FindIndex(n => !n.Pack);
                _noises.RemoveAt(old >= 0 ? old : 0);
            }
            _noises.Add(new Noise { At = at, Radius = radius, Until = until, Urgent = urgent, Own = own, Pack = pack });
        }


        /// <summary>El ruido más cercano que alcanza a quien escucha.</summary>
        public bool Heard(Vector3 listener, bool pulsesOnly, out Vector3 at, out bool urgent, out bool strong, out bool pack)
        {
            pack = false;
            at = Vector3.Zero;
            urgent = false;
            strong = false;
            float carry = Night.Is ? NoiseSettings.NightCarry : 1f, best = float.MaxValue;
            foreach (var noise in _noises.Concat(new[] { _steady }))
            {
                if (Game.GameTime >= noise.Until || pulsesOnly && noise == _steady) continue;
                float distance = listener.DistanceTo(noise.At);
                // Un ruido suelto (disparo, claxon…) llega a todo su alcance mientras dura (3 s): si se encogiera, los lejanos,
                // que solo piensan de vez en cuando, nunca lo oirían a tiempo.
                if (distance > noise.Radius * carry || distance >= best) continue;
                best = distance;
                at = noise.At;
                urgent = noise.Urgent;
                // Fuerte: del jugador y de alcance grande (disparo, golpe, claxon, sprint, coche).
                strong = noise.Own && noise.Radius >= NoiseSettings.Strong;
                pack = noise.Pack;
            }
            return best < float.MaxValue;
        }
    }
}
