using System;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Nueve carriles paralelos a la ruta, uno cada metro a lo ancho de la carretera. Cada uno se barre con rayos hasta 120 m.
    /// Prioridad absoluta: no ir pegado a muros, vallas y demás del entorno (se penaliza mucho); después, evitar lo fijo en el
    /// propio carril, y entre dos males, preferir carriles con objetos que se pueden empujar antes que con fijos. Lo que se mueve se ignora.
    /// El camión va por el del medio mientras esté limpio y cambia de carril con tiempo, mucho antes de llegar al obstáculo.
    /// </summary>
    internal sealed class LaneScan
    {
        // Distancia lateral de cada carril al eje (derecha positivo).
        private static readonly float[] Lanes = { -4f, -3f, -2f, -1f, 0f, 1f, 2f, 3f, 4f };
        private const int Steps = 15, Middle = 4, PerTick = 2;
        private const float StepLen = 8f, Reach = StepLen * Steps, Wide = 1.3f, Outer = 2.4f, Cost = 3f, Hysteresis = 8f, Calm = 90f, Smooth = 0.2f;
        private const float WallCost = 7f, WallCap = 70f, PushCost = 4f, PushCap = 12f;
        private static readonly float[] Heights = { 0.5f, 1.1f };

        private readonly Probe _probe;
        private readonly Vehicle _truck;
        private readonly float[] _clear = new float[9], _wall = new float[9], _push = new float[9];
        private int _tick, _chosen = Middle, _logAt;

        public LaneScan(Probe probe, Vehicle truck)
        {
            _probe = probe;
            _truck = truck;
            for (int i = 0; i < Lanes.Length; i++) _clear[i] = Reach;
        }

        /// <summary>Cuánto se corre el camión del eje (derecha positivo), ya suavizado.</summary>
        public float Offset { get; private set; }

        public void Update(Corridor route, float sTruck, float end, string tag)
        {
            if (route == null) { Offset = 0f; return; }
            for (int n = 0; n < PerTick; n++)
            {
                int lane = (_tick * PerTick + n) % Lanes.Length;
                Sweep(route, sTruck, Math.Min(end, sTruck + Reach), lane);
            }
            _tick++;
            int best = _chosen;
            if (_clear[Middle] >= Calm && _wall[Middle] <= 0f && _push[Middle] <= 0f) best = Middle;
            else
            {
                float top = Score(_chosen);
                for (int i = 0; i < Lanes.Length; i++)
                    if (Score(i) > top + Hysteresis) { top = Score(i); best = i; }
            }
            if (best != _chosen && Game.GameTime >= _logAt)
            {
                _logAt = Game.GameTime + 2000;
                Diagnostics.StuckLog.Add(_truck.Position, $"[{tag}] carril: cambia a {Lanes[best]:+0;-0;0} m (libre {_clear[best]:0} m, entorno {_wall[best]:0}, empujable {_push[best]:0}; el del medio {_clear[Middle]:0} m, entorno {_wall[Middle]:0})");
            }
            _chosen = best;
            Offset += (Lanes[_chosen] - Offset) * Smooth;
        }

        // Metros libres hasta lo fijo, menos lo que cuesta ir pegado a muros y vallas del entorno (lo primero) y por objetos empujables.
        private float Score(int lane) => _clear[lane] - Math.Abs(Lanes[lane]) * Cost - _wall[lane] - _push[lane];

        private void Sweep(Corridor route, float sTruck, float end, int lane)
        {
            float offset = Lanes[lane];
            float ground = _truck.Position.Z - _probe.Floor;
            float baseZ = route.PointAt(sTruck).Z;
            float clear = Reach, wall = 0f, push = 0f;
            for (int k = 0; k < Steps; k++)
            {
                float s0 = sTruck + 2f + k * StepLen, s1 = Math.Min(end, s0 + StepLen);
                if (s0 >= end) break;
                var a = route.PointAt(s0);
                var b = route.PointAt(s1);
                var way = b - a;
                way.Z = 0f;
                if (way.LengthSquared() < 0.01f) continue;
                way.Normalize();
                var right = new Vector3(way.Y, -way.X, 0f);
                // Un carril que ni es carretera no vale: acaba ahí.
                if (Math.Abs(offset) > 0.1f && k % 3 == 0 && !Function.Call<bool>(Hash.IS_POINT_ON_ROAD, a.X + right.X * offset, a.Y + right.Y * offset, a.Z, 0)) { clear = Math.Min(clear, k * StepLen); break; }
                bool blocked = false;
                foreach (float height in Heights)
                    foreach (float side in new[] { 0f, Wide, -Wide })
                    {
                        var hit = Cast(a, b, right, offset + side, a.Z - baseZ + ground + height, b.Z - baseZ + ground + height);
                        if (!hit.Blocked || hit.Moving) continue;
                        if (hit.Pushable) { push = Math.Min(PushCap, push + PushCost); continue; }
                        clear = Math.Min(clear, k * StepLen + a.DistanceTo2D(hit.At));
                        blocked = true;
                    }
                if (blocked) break;
                // Muros y vallas pegados al carril (fuera de la anchura del camión): cuanto más tramo pegado, peor.
                foreach (float side in new[] { Outer, -Outer })
                {
                    var hit = Cast(a, b, right, offset + side, a.Z - baseZ + ground + 0.8f, b.Z - baseZ + ground + 0.8f);
                    if (hit.Blocked && !hit.Moving && !hit.Pushable) { wall = Math.Min(WallCap, wall + WallCost); break; }
                }
            }
            _clear[lane] = clear;
            _wall[lane] = wall;
            _push[lane] = push;
        }

        private Probe.Hit Cast(Vector3 a, Vector3 b, Vector3 right, float lateral, float za, float zb)
        {
            var from = a + right * lateral;
            var to = b + right * lateral;
            from.Z = za;
            to.Z = zb;
            return _probe.Cast(from, to);
        }
    }
}
