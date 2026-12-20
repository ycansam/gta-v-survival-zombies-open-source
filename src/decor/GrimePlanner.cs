using System;
using System.Collections.Generic;
using UltimoRefugio.Config;

namespace UltimoRefugio.Decor
{
    /// <summary>Anillo de basura y escombros al pie de un edificio señalado (el hollín es solo de props).</summary>
    internal sealed class GrimePlanner
    {
        /// <summary>Nulo si la red de carreteras aún no está lista.</summary>
        public List<DecorSpot> Plan(BuildingSites.Site site, Random r, RoadClearance road)
        {
            var spots = new List<DecorSpot>();
            if (!road.Ready) return null;
            int wanted = Math.Min(r.Next(10, 17), DecorSettings.MaxPerBuilding);
            for (int i = 0; i < wanted; i++)
            {
                double angle = r.NextDouble() * Math.PI * 2;
                float distance = site.radio + (float)r.NextDouble() * 8f;
                float x = site.x + (float)(Math.Cos(angle) * distance), y = site.y + (float)(Math.Sin(angle) * distance);
                if (!road.Measure(x, y, out float d, out float z, out bool highway)) return null;
                if (d < RoadClearance.Half(highway) + 1.5f) continue;
                int v = r.Next(100);
                var kind = v < 30 ? DecorKind.Pile : v < 50 ? DecorKind.Bag : v < 65 ? DecorKind.Bin : v < 85 ? DecorKind.Block : DecorKind.Litter;
                spots.Add(PlanHelp.Spot(kind, x, y, z, r, true));
            }
            return spots;
        }
    }
}
