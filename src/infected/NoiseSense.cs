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
            /// <summary>Interior donde suena; 0 en la calle.</summary>
            public int Interior;
            public bool Urgent;
            /// <summary>Lo hace el jugador (no un tiroteo ajeno ni un grito).</summary>
            public bool Own;
            /// <summary>Llamada de grupo de un infectado que golpea: no es del jugador ni cuenta para el radar.</summary>
            public bool Pack;
        }

        private readonly List<Noise> _noises = new List<Noise>();
        private readonly Noise _steady = new Noise();
        private float _pulse, _walk;
        private int _pulseUntil;

        public Gunfights Shots { get; } = new Gunfights();
        /// <summary>Último ruido suelto del jugador (tiro, explosión, claxon, nido ardiendo).</summary>
        public int OwnPulseAt { get; private set; }

        /// <summary>Lo que hace sonar el jugador; llamada de cada fotograma.</summary>
        public void Listen(Ped player)
        {
            _noises.RemoveAll(n => Game.GameTime >= n.Until);
            Shots.Update(player, this);
            if (player.IsShooting)
            {
                float radius = Loudness.Of(player) * NoiseSettings.PlayerShotScale;
                if (radius > 0f) Emit(player.Position, radius, true, true);
            }
            // Ruido continuo de coche (según la velocidad) o de carrera; andando casi no se oye y con sigilo nada.
            float steady = Presence.StepRadius(player);
            _steady.At = player.Position;
            _steady.Interior = Indoors.At(player.Position);
            _steady.Radius = steady * StormCover.Hearing;
            _steady.Until = steady >= 2f ? Game.GameTime + 200 : 0;
            _steady.Own = true;
            _walk = steady;
            var p = player.Position;
            // No hay coordenadas de la explosión: solo cuenta si es cerca y se sitúa en el jugador.
            if (Function.Call<bool>(Hash.IS_EXPLOSION_IN_SPHERE, -1, p.X, p.Y, p.Z, NoiseSettings.ExplosionWatch))
                Emit(p, NoiseSettings.Explosion, true, true);
            if (player.CurrentVehicle is Vehicle car && Function.Call<bool>(Hash.IS_HORN_ACTIVE, car))
                Emit(car.Position, NoiseSettings.Horn, false, true);
        }

        /// <summary>Hasta dónde se oye ahora al jugador (para dibujarlo en el minimapa).</summary>
        public float Reach
        {
            get
            {
                if (Indoors.Is(Game.Player.Character)) return 0f;
                float carry = Night.Is ? NoiseSettings.NightCarry : 1f;
                // El pulso ya lleva la lluvia descontada (Emit); el ruido continuo, no.
                float pulse = Game.GameTime < _pulseUntil ? _pulse : 0f;
                return System.Math.Max(_walk * StormCover.Hearing, pulse) * carry;
            }
        }

        public void Emit(Vector3 at, float radius, bool urgent = false, bool own = false, bool pack = false)
        {
            // La lluvia tapa lo que hace el jugador, no los tiroteos ajenos ni los gritos.
            if (own) radius *= StormCover.Hearing;
            if (own && !pack)
            {
                OwnPulseAt = Game.GameTime;
                // El círculo del minimapa mantiene un momento el ruido más fuerte.
                if (Game.GameTime >= _pulseUntil || radius >= _pulse)
                {
                    _pulse = radius;
                    _pulseUntil = Game.GameTime + NoiseSettings.PulseShownMs;
                }
            }
            int until = Game.GameTime + NoiseSettings.LingerMs;
            int interior = Indoors.At(at);
            if (pack && _noises.Count(n => n.Pack) >= NoiseSettings.PackMaxNoises)
            {
                // Las llamadas de grupo no desplazan a los ruidos de verdad: si no caben, se funde con la más cercana.
                var near = _noises.Where(n => n.Pack).OrderBy(n => n.At.DistanceTo(at)).First();
                near.At = at;
                near.Interior = interior;
                near.Until = until;
                return;
            }
            foreach (var noise in _noises)
            {
                if (noise.Pack != pack || noise.Interior != interior) continue;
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
            _noises.Add(new Noise { At = at, Interior = interior, Radius = radius, Until = until, Urgent = urgent, Own = own, Pack = pack });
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
                if (!Acoustics.Reaches(noise.Interior, listener)) continue;
                best = distance;
                at = noise.At;
                urgent = noise.Urgent;
                // Fuerte: del jugador y de alcance grande (disparo, explosión, claxon, sprint, coche).
                strong = noise.Own && noise.Radius >= NoiseSettings.Strong;
                pack = noise.Pack;
            }
            return best < float.MaxValue;
        }
    }
}
