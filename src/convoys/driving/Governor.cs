using System;
using GTA;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Convoys
{
    /// <summary>Regula la velocidad: frena a tiempo ante lo que haya delante y con el remolque muy cruzado.</summary>
    internal sealed class Governor
    {
        private const float Braking = 2.5f, Margin = 6f, Crawl = 2f, Folded = 35f, FoldedSpeed = 3f;
        private float _ordered = -1f;

        public float Target { get; private set; }

        /// <param name="free">Metros libres delante.</param>
        /// <param name="articulation">Grados entre el camión y el remolque.</param>
        public void Apply(Ped driver, float free, float articulation, float limit)
        {
            // v² = 2·a·d: la que permite parar antes del obstáculo.
            float v = (float)Math.Sqrt(2f * Braking * Math.Max(0f, free - Margin));
            v = Math.Max(Crawl, Math.Min(limit, v));
            if (Math.Abs(articulation) > Folded) v = Math.Min(v, FoldedSpeed);
            Target = v;
            if (Math.Abs(v - _ordered) < 0.5f) return;
            _ordered = v;
            Function.Call(Hash.SET_DRIVE_TASK_CRUISE_SPEED, driver, v);
        }

        /// <summary>Tras una orden nueva de conducción hay que volver a fijar la velocidad.</summary>
        public void Forget() => _ordered = -1f;
    }
}
