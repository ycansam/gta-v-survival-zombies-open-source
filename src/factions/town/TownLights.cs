using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>Las luces y los fuegos de una ciudad: con el apagón, lo que dibuja el mod es lo único que alumbra.</summary>
    internal sealed class TownLights
    {
        private const float Visible = 150f;
        private const int Dusk = 19, Dawn = 7, MaxLights = 24, RefreshMs = 500;
        private const string Flames = "ent_amb_barrel_fire";

        private readonly bool _army;
        private readonly Vector3 _center;
        private readonly Action<string> _log;
        private readonly List<(Vector3 At, Glow Kind)> _glows = new List<(Vector3, Glow)>();
        private readonly List<Vector3> _unlit = new List<Vector3>();
        private readonly List<int> _fires = new List<int>();
        private List<(Vector3 At, Glow Kind)> _shown = new List<(Vector3, Glow)>();
        private int _next;
        private bool _failed;

        public TownLights(bool army, Vector3 center, Action<string> log)
        {
            _army = army;
            _center = center;
            _log = log;
        }

        public void Add(PlacedLot lot, TownFrame frame)
        {
            foreach (var (x, y, z, kind) in lot.Lot.Plan.Glows)
            {
                var at = frame.World(lot.Local(x, y));
                at.Z = frame.World(Vector2.Zero).Z;
                if (Spawn.Ground(at, out var ground)) at = ground;
                at.Z += z;
                _glows.Add((at, kind));
                if (kind == Glow.Fire) _unlit.Add(at);
            }
        }

        /// <summary>Se llama en cada fotograma: las luces solo duran uno.</summary>
        public void Draw(Ped player)
        {
            bool refresh = Game.GameTime >= _next;
            if (refresh)
            {
                _next = Game.GameTime + RefreshMs;
                Kindle();
                _shown = _glows.OrderByDescending(g => g.Kind == Glow.Beam)
                    .ThenBy(g => g.At.DistanceTo(player.Position)).Take(MaxLights).ToList();
            }
            int hour = World.CurrentTimeOfDay.Hours;
            if (hour < Dusk && hour >= Dawn || player.Position.DistanceTo2D(_center) > Visible) return;
            foreach (var (at, kind) in _shown) Shine(at, kind);
        }

        public void Stop()
        {
            foreach (var fire in _fires) Function.Call(Hash.REMOVE_PARTICLE_FX, fire, false);
            _fires.Clear();
            _unlit.Clear();
            _glows.Clear();
            _shown.Clear();
        }

        // Los bidones arden de día y de noche; el efecto se carga en diferido.
        private void Kindle()
        {
            if (_unlit.Count == 0) return;
            Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core");
            if (!Function.Call<bool>(Hash.HAS_NAMED_PTFX_ASSET_LOADED, "core")) return;
            foreach (var at in _unlit.ToList())
            {
                Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
                int fire = Function.Call<int>(Hash.START_PARTICLE_FX_LOOPED_AT_COORD, Flames,
                    at.X, at.Y, at.Z - 0.3f, 0f, 0f, 0f, 1f, false, false, false, false);
                if (fire != 0)
                {
                    _fires.Add(fire);
                    _unlit.Remove(at);
                }
                else if (!_failed)
                {
                    _failed = true;
                    _log("0|fuego|0");
                }
            }
        }

        private void Shine(Vector3 at, Glow kind)
        {
            switch (kind)
            {
                case Glow.Flood:
                    Point(at, _army ? (235, 240, 255) : (255, 210, 150), 18f, 4f);
                    break;
                case Glow.Fire:
                    float flicker = (float)Math.Sin(Game.GameTime / 90.0 + at.X) * 0.6f
                        + (float)Math.Sin(Game.GameTime / 37.0 + at.Y) * 0.4f;
                    Point(at, (255, 120, 40), 7f, 3.5f + flicker);
                    break;
                case Glow.Bulb:
                    Point(at, _army ? (255, 235, 210) : (255, 190, 120), 5f, 2.5f);
                    break;
                default:
                    Sweep(at, _army ? (240, 245, 255) : (255, 220, 170));
                    break;
            }
        }

        // Foco de torre: mira hacia fuera y va barriendo.
        private void Sweep(Vector3 at, (int R, int G, int B) color)
        {
            var away = at - _center;
            double angle = Math.Atan2(away.Y, away.X) + Math.Sin(Game.GameTime / 2500.0) * 0.6;
            var direction = new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), -0.35f);
            Function.Call(Hash.DRAW_SPOT_LIGHT, at.X, at.Y, at.Z, direction.X, direction.Y, direction.Z,
                color.R, color.G, color.B, 60f, 10f, 0f, 14f, 1f);
        }

        private static void Point(Vector3 at, (int R, int G, int B) color, float range, float intensity) =>
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, at.X, at.Y, at.Z, color.R, color.G, color.B, range, intensity);
    }
}
