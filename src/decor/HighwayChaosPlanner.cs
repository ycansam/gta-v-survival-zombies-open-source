using System;
using System.Collections.Generic;
using UltimoRefugio.Config;

namespace UltimoRefugio.Decor
{
    /// <summary>
    /// Caos de huida en autopistas: coches, camiones, autobuses y motos destrozados (vehículos reales vía ScenicCars) repartidos al azar
    /// por calzada y arcenes, con restos de accidente alrededor. GapGuard (modo autopista) deja siempre un paso libre de 4 m por tramo.
    /// </summary>
    internal sealed class HighwayChaosPlanner
    {
        /// <summary>Calzada (12 m) más arcén.</summary>
        private const float Reach = 12.5f, Inset = 6f;

        private struct Placed { public float X, Y, Radius; }

        /// <summary>Nulo si la red de carreteras aún no está lista (la celda espera).</summary>
        public List<DecorSpot> Plan(int cx, int cy, Random r, RoadClearance road)
        {
            var spots = new List<DecorSpot>();
            if (!road.Ready) return null;
            int wrecks = Scale(DecorSettings.ChaosWrecks, r), props = Scale(DecorSettings.ChaosProps, r);
            var guard = new GapGuard(road, true);
            var frames = new List<SegFrame>();
            var placed = new List<Placed>();
            int doneWrecks = 0, doneProps = 0;
            for (int t = 0; t < (wrecks + props) * 8 && (doneWrecks < wrecks || doneProps < props); t++)
            {
                // Margen respecto al borde de la celda: los huecos de celdas vecinas no se pisan entre sí.
                float x = cx * DecorSettings.Cell + Inset + (float)r.NextDouble() * (DecorSettings.Cell - Inset * 2f);
                float y = cy * DecorSettings.Cell + Inset + (float)r.NextDouble() * (DecorSettings.Cell - Inset * 2f);
                if (ParkZones.Contains(x, y)) continue;
                if (!road.Measure(x, y, out float d, out float z, out bool highway, out bool track)) return null;
                if (!highway || track || d > Reach || float.IsNaN(z)) continue;
                road.Frames(x, y, Reach + 1f, frames);
                int best = -1;
                for (int i = 0; i < frames.Count; i++)
                    if (frames[i].Highway && !frames[i].Track && (best < 0 || frames[i].Dist < frames[best].Dist)) best = i;
                if (best < 0) continue;
                var f = frames[best];
                bool wreck = doneWrecks < wrecks && (doneProps >= props || r.Next(2) == 0);
                if (wreck)
                {
                    if (!Wreck(spots, placed, guard, r, x, y, f)) continue;
                    doneWrecks++;
                    int extra = r.Next(0, 4);
                    for (int k = 0; k < extra && doneProps < props; k++)
                    {
                        PlanHelp.Around(r, x, y, 3.5f, out float sx, out float sy);
                        if (Prop(spots, guard, r, sx, sy, road)) doneProps++;
                    }
                }
                else if (Prop(spots, guard, r, x, y, road)) doneProps++;
            }
            return spots;
        }

        private static int Scale(int n, Random r)
        {
            float v = n * DecorSettings.ChaosIntensity;
            int whole = (int)v;
            return whole + (r.NextDouble() < v - whole ? 1 : 0);
        }

        // Estilo del siniestro: a favor de la vía, empotrado contra el borde, atravesado o girado al azar.
        private static bool Wreck(List<DecorSpot> spots, List<Placed> placed, GapGuard guard, Random r, float x, float y, SegFrame f)
        {
            float road = (float)(Math.Atan2(-f.Dx, f.Dy) * 180.0 / Math.PI), heading;
            int style = r.Next(100);
            if (style < 25 && Math.Abs(f.Lateral) >= 8.5f) heading = road + (r.Next(2) == 0 ? 0f : 180f) + (r.Next(2) == 0 ? 1f : -1f) * (20f + (float)r.NextDouble() * 30f);
            else if (style < 65) heading = road + (r.Next(2) == 0 ? 0f : 180f) + (float)(r.NextDouble() * 24 - 12);
            else if (style < 85) heading = road + 90f + (float)(r.NextDouble() * 50 - 25);
            else heading = r.Next(360);
            int roll = r.Next(100);
            // Largo y ancho medios en metros según la clase.
            float length = 2.4f, width = 1.1f;
            string prefix = null;
            if (roll >= 90) { length = 1.1f; width = 0.5f; prefix = "bike"; }
            else if (roll >= 76) { length = 4.5f; width = 1.4f; prefix = "truk"; }
            else if (roll >= 68) { length = 6f; width = 1.5f; prefix = "bus"; }
            double h = heading * Math.PI / 180.0;
            float fx = (float)-Math.Sin(h), fy = (float)Math.Cos(h);
            float cos = Math.Abs(fx * f.Dx + fy * f.Dy), sin = Math.Abs(fx * f.Dy - fy * f.Dx);
            float along = length * cos + width * sin, lateral = length * sin + width * cos, radius = Math.Max(along, lateral) + 0.3f;
            foreach (var p in placed)
            {
                float dx = p.X - x, dy = p.Y - y, need = p.Radius + radius;
                if (dx * dx + dy * dy < need * need) return false;
            }
            if (!guard.TryAdd(x, y, along, lateral, out float z)) return false;
            placed.Add(new Placed { X = x, Y = y, Radius = radius });
            var spot = PlanHelp.Spot(DecorKind.Wreck, x, y, z, r, true);
            spot.AllowRoad = true;
            spot.Heading = heading;
            spot.Prefix = prefix;
            spots.Add(spot);
            return true;
        }

        // Restos de accidente con colisión (movibles al chocar): conos, barreras, neumáticos, cajas de camión y basura.
        private static bool Prop(List<DecorSpot> spots, GapGuard guard, Random r, float x, float y, RoadClearance road)
        {
            if (!road.Measure(x, y, out float d, out _, out bool highway, out bool track) || !highway || track || d > Reach || ParkZones.Contains(x, y)) return false;
            int v = r.Next(100);
            DecorKind kind; string prefix; float side, radius;
            if (v < 30) { kind = DecorKind.Bin; prefix = "prop_roadcone"; side = 1f; radius = 0.4f; }
            else if (v < 50) { kind = DecorKind.Fence; prefix = "prop_barrier_work"; side = 3.5f; radius = 1.2f; }
            else if (v < 62) { kind = DecorKind.Fence; prefix = "prop_barriercrash"; side = 3.5f; radius = 1.2f; }
            else if (v < 78) { kind = DecorKind.Pile; prefix = "prop_rub_tyre"; side = 1.5f; radius = 0.6f; }
            else if (v < 90) { kind = DecorKind.Pile; prefix = "prop_rub_box"; side = 2.5f; radius = 1f; }
            else { kind = DecorKind.Litter; prefix = null; side = 1.2f; radius = 0.4f; }
            if (!guard.TryAdd(x, y, radius, out float z)) return false;
            var spot = PlanHelp.Spot(kind, x, y, z, r, true);
            spot.AllowRoad = true;
            spot.MaxSide = side;
            spot.Prefix = prefix;
            // Algunas barreras quedan tumbadas.
            if (kind == DecorKind.Fence && r.Next(100) < 40) spot.Roll = 88f + (float)r.NextDouble() * 4f;
            spots.Add(spot);
            return true;
        }
    }
}
