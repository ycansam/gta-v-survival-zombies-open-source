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
        }

        private readonly List<Noise> _noises = new List<Noise>();
        private readonly Noise _steady = new Noise();
        private float _peak, _walk;
        private int _peakUntil, _lastCar;
        private float _lastBody, _lastSpeed;

        /// <summary>Lo que hace sonar el jugador; llamada de cada fotograma.</summary>
        public void Listen(Ped player)
        {
            _noises.RemoveAll(n => Game.GameTime >= n.Until);
            if (player.IsShooting)
            {
                float radius = Loudness.Of(player);
                if (radius > 0f) { Emit(player.Position, radius); Show(radius); }
            }
            // Ruido continuo de coche (según la velocidad) o de carrera; andando casi no se oye y con sigilo nada.
            float steady = Presence.StepRadius(player);
            _steady.At = player.Position;
            _steady.Radius = steady;
            _steady.Until = steady >= 2f ? Game.GameTime + 200 : 0;
            _walk = steady;
            var p = player.Position;
            // No hay coordenadas de la explosión: solo cuenta si es cerca y se sitúa en el jugador.
            if (Function.Call<bool>(Hash.IS_EXPLOSION_IN_SPHERE, -1, p.X, p.Y, p.Z, NoiseSettings.ExplosionWatch))
            {
                Emit(p, NoiseSettings.Explosion, true);
                Show(NoiseSettings.Explosion);
            }
            if (player.CurrentVehicle is Vehicle car) Drive(car);
            else _lastCar = 0;
        }

        private void Drive(Vehicle car)
        {
            if (Function.Call<bool>(Hash.IS_HORN_ACTIVE, car)) { Emit(car.Position, NoiseSettings.Horn); Show(NoiseSettings.Horn); }
            float body = car.BodyHealth;
            if (_lastCar == car.Handle && _lastSpeed > NoiseSettings.CrashSpeed && _lastBody - body >= NoiseSettings.CrashDent)
            {
                Emit(car.Position, NoiseSettings.Crash);
                Show(NoiseSettings.Crash);
            }
            _lastCar = car.Handle;
            _lastBody = body;
            _lastSpeed = car.Speed;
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
                return System.Math.Max(_walk, pulse) * carry;
            }
        }

        public void Emit(Vector3 at, float radius, bool urgent = false)
        {
            int until = Game.GameTime + NoiseSettings.LingerMs;
            foreach (var noise in _noises)
            {
                if (noise.At.DistanceTo(at) >= NoiseSettings.Merge) continue;
                noise.At = at;
                noise.Radius = System.Math.Max(noise.Radius, radius);
                noise.Until = until;
                noise.Urgent |= urgent;
                return;
            }
            if (_noises.Count >= NoiseSettings.MaxNoises) _noises.RemoveAt(0);
            _noises.Add(new Noise { At = at, Radius = radius, Until = until, Urgent = urgent });
        }

        /// <summary>El ruido más cercano que alcanza a quien escucha.</summary>
        public bool Heard(Vector3 listener, bool pulsesOnly, out Vector3 at, out bool urgent)
        {
            at = Vector3.Zero;
            urgent = false;
            float carry = Night.Is ? NoiseSettings.NightCarry : 1f, best = float.MaxValue;
            foreach (var noise in _noises.Concat(new[] { _steady }))
            {
                if (Game.GameTime >= noise.Until || pulsesOnly && noise == _steady) continue;
                float distance = listener.DistanceTo(noise.At);
                // Los ruidos sueltos (disparo, claxon…) se apagan en 3 s, igual que el círculo del minimapa; el continuo no decae.
                float fade = noise == _steady ? 1f : System.Math.Max(0f, (noise.Until - Game.GameTime) / (float)NoiseSettings.LingerMs);
                if (distance > noise.Radius * carry * fade || distance >= best) continue;
                best = distance;
                at = noise.At;
                urgent = noise.Urgent;
            }
            return best < float.MaxValue;
        }
    }
}
