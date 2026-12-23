using System.Collections.Generic;

namespace UltimoRefugio.Campaign
{
    /// <summary>Misión: dónde se activa y sus pasos en orden.</summary>
    internal sealed class Mission
    {
        public int Number;
        public string Title;
        public string Brief;

        /// <summary>Activador en el mundo; nulo empieza sola al acabar la anterior.</summary>
        public Spot? Start;
        public string StartPrompt;
        public float StartRadius = 4f;

        /// <summary>Reparto que espera junto al activador antes de aceptar la misión.</summary>
        public System.Action<IStage> Setup;

        public readonly List<Step> Steps = new List<Step>();

        public Mission Add(params Step[] steps)
        {
            Steps.AddRange(steps);
            return this;
        }
    }
}
