using System;

namespace UltimoRefugio.Convoys
{
    /// <summary>La velocidad que conviene: curvas, bloqueos, lo que se mueve delante y el remolque cruzado. Sin mínimo.</summary>
    internal sealed class Governor
    {
        private const float Braking = 3f, CurveBraking = 1.6f, Folded = 35f, FoldedSpeed = 4f;

        public float Target { get; private set; }

        public float Compute(PathSweep sweep, float articulation, float limit)
        {
            float v = limit;
            // v² = 2·a·d: parar antes de un cierre total.
            if (sweep.Full) v = Math.Min(v, (float)Math.Sqrt(2f * Braking * Math.Max(0f, sweep.FixedAt - 15f)));
            if (sweep.MovingAt < 999f) v = Math.Min(v, Math.Max(0f, sweep.MovingSpeed + (sweep.MovingAt - 20f) / 3f));
            float curve = (float)Math.Sqrt(sweep.CurveSpeed * sweep.CurveSpeed + 2f * CurveBraking * Math.Max(0f, sweep.CurveDist - 10f));
            v = Math.Min(v, curve);
            if (Math.Abs(articulation) > Folded) v = Math.Min(v, FoldedSpeed);
            Target = v;
            return v;
        }
    }
}
