using System;

namespace UltimoRefugio.FirstPerson
{
    /// <summary>Cabeceo al andar y respiración en reposo, como grados de inclinación.</summary>
    internal sealed class BodyRhythm
    {
        private float _phase, _breathPhase, _amplitude, _frequency = 1.8f;

        /// <summary>Verdadero en el fotograma en que se apoya un pie.</summary>
        public bool Step { get; private set; }

        public float Update(BodyState body, FirstPersonSettings settings, float seconds)
        {
            var (frequency, amplitude) = Pattern(body.Gait);
            if (body.Heavy) { frequency *= 0.88f; amplitude *= 1.3f; }
            if (body.Exhausted) amplitude *= 1.2f;
            if (body.Aiming || body.Busy) amplitude = 0f;
            float blend = Math.Min(1f, seconds * (10f - 8f * settings.Smoothing));
            _amplitude += (amplitude - _amplitude) * blend;
            _frequency += (frequency - _frequency) * blend;

            float before = _phase;
            _phase += seconds * _frequency * 2f * (float)Math.PI;
            Step = amplitude > 0f && Math.Floor(_phase / (2.0 * Math.PI)) > Math.Floor(before / (2.0 * Math.PI));
            if (_phase > 1000f) _phase -= (float)(2.0 * Math.PI) * 150f;

            float bob = (float)Math.Sin(_phase) * _amplitude * settings.HeadBob;
            // Cojera: un paso de cada dos pesa más.
            if (body.Injured) bob *= 1f + 0.6f * settings.Injury * (float)Math.Max(0.0, Math.Sin(_phase * 0.5f));

            float rate = 0.25f + 0.55f * body.Exertion + (body.Injured || body.Starved ? 0.15f : 0f);
            _breathPhase = (_breathPhase + seconds * rate * 2f * (float)Math.PI) % (float)(2.0 * Math.PI);
            float depth = body.Aiming ? 0f : 0.04f + 0.18f * body.Exertion + (body.Injured ? 0.06f : 0f);
            return bob + (float)Math.Sin(_breathPhase) * depth * settings.Breath;
        }

        public void Reset()
        {
            _amplitude = _phase = _breathPhase = 0f;
            Step = false;
        }

        // Pasos por segundo y grados.
        private static (float, float) Pattern(Gait gait)
        {
            switch (gait)
            {
                case Gait.Stroll: return (1.4f, 0.14f);
                case Gait.Walk: return (1.8f, 0.22f);
                case Gait.Run: return (2.5f, 0.34f);
                case Gait.Sprint: return (3.0f, 0.5f);
                case Gait.Crouch: return (1.3f, 0.1f);
                default: return (1.8f, 0f);
            }
        }
    }
}
