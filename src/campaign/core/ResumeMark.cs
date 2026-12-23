using System.Collections.Generic;

namespace UltimoRefugio.Campaign
{
    internal struct VehicleMark
    {
        public string Id, Model;
        public Spot At;
    }

    internal struct HostileMark
    {
        public string Id;
        public bool Guards;
        public Spot At;
        /// <summary>Los que quedaban en pie o por aparecer; cero es un grupo ya vencido.</summary>
        public int Count;
        public float Radius;
    }

    /// <summary>Cómo está la misión en un paso: con ella se reaparece tras morir y se sigue al cargar.</summary>
    internal sealed class ResumeMark
    {
        private const float Gap = 12f;

        public int Mission, Step;
        /// <summary>Lo ya hecho dentro del paso (<see cref="Campaign.Step.Partial"/>).</summary>
        public int Done;
        public Spot Player;
        /// <summary>Vehículo de la misión en el que iba el jugador; nulo si iba a pie.</summary>
        public string Riding;
        public readonly List<VehicleMark> Vehicles = new List<VehicleMark>();
        public readonly List<HostileMark> Hostiles = new List<HostileMark>();

        /// <summary>Dónde se reaparece: donde empezó el paso, apartado unos metros de los enemigos que queden.</summary>
        public Spot Safe
        {
            get
            {
                var at = Player;
                for (int pass = 0; pass < 3; pass++)
                    foreach (var group in Hostiles)
                    {
                        float keep = group.Radius + Gap, gap = at.Flat(group.At);
                        if (group.Count <= 0 || gap >= keep) continue;
                        float dx = gap > 0.1f ? (at.X - group.At.X) / gap : 0f, dy = gap > 0.1f ? (at.Y - group.At.Y) / gap : -1f;
                        at = new Spot(group.At.X + dx * keep, group.At.Y + dy * keep, at.Z, at.Heading);
                    }
                return at;
            }
        }
    }
}
