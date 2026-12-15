using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Convoys
{
    /// <summary>Todos los transportes del mapa: avanzan, toman cuerpo cerca y se reponen.</summary>
    internal sealed class Traffic
    {
        private static readonly float[] Shifts = { 0f, 60f, -60f, 130f, -130f };
        private readonly List<Convoy> _convoys = new List<Convoy>();
        private readonly List<int> _replace = new List<int>();
        private readonly RoadSense _roads;
        private int _last, _turn;

        private readonly Corridors _corridors;
        private readonly Planner _planner;
        private readonly Occupancy _occupancy;

        public Traffic(RoadSense roads, Corridors corridors, Planner planner, Occupancy occupancy)
        {
            _occupancy = occupancy;
            _planner = planner;
            _corridors = corridors;
            _roads = roads;
            for (int i = 0; i < ConvoySettings.Count; i++) _convoys.Add(Make(i));
        }

        public IReadOnlyList<Convoy> All => _convoys;

        /// <summary>Dónde están los que tienen cuerpo.</summary>
        public IEnumerable<Vector3> Bodies => _convoys.Where(c => c.Body != null).Select(c => c.At);

        public void Update(Ped player, IReadOnlyList<Ped> threats, RelationshipGroup group)
        {
            float seconds = _last == 0 ? 0f : Math.Min(2000, Game.GameTime - _last) / 1000f;
            _last = Game.GameTime;
            foreach (var convoy in _convoys.ToList())
            {
                _planner.Update(convoy);
                React(convoy, convoy.Tick());
                if (convoy.Body == null) Travel(convoy, player, group, seconds);
                else Run(convoy, player, threats);
            }
            foreach (int due in _replace.Where(t => Game.GameTime >= t).ToList())
            {
                _replace.Remove(due);
                _convoys.Add(Make(Spawn.Next(0, ConvoySettings.Routes.Length)));
            }
        }

        /// <summary>Conducción de los que tienen cuerpo; va en el tick rápido.</summary>
        public void Drive()
        {
            // Rayos de este tick: los cuerpos se turnan para que ninguno se quede sin ver.
            Probe.Budget = 120;
            var bodies = _convoys.Where(c => c.Body != null).ToList();
            if (bodies.Count == 0) return;
            _occupancy.Refresh(bodies.Select(b => b.At).ToList());
            for (int i = 0; i < bodies.Count; i++)
            {
                var convoy = bodies[(i + _turn) % bodies.Count];
                convoy.Body.Steer(convoy.Aim, convoy.Plan);
            }
            _turn++;
        }

        public void Clear()
        {
            _roads.Restore();
            foreach (var convoy in _convoys)
            {
                convoy.Body?.Delete();
                convoy.Body = null;
            }
        }

        // Al acabar una fase, lo que se ve cambia con ella.
        private static void React(Convoy convoy, Convoy.Change change)
        {
            var body = convoy.Body;
            if (change == Convoy.Change.Unloaded) body?.Unload();
            else if (change == Convoy.Change.Left)
            {
                body?.Reload();
                body?.Release(convoy.Aim);
            }
        }

        /// <summary>Comercio con uno parado y cerca; verdadero si ha atendido la tecla.</summary>
        public bool Use(Ped player, Camps.TradeMenu trade)
        {
            foreach (var convoy in _convoys)
            {
                if (convoy.Body == null || !convoy.Stopped || convoy.Body.Position.DistanceTo2D(player.Position) > 9f) continue;
                if (convoy.Cargo.Stall is Camps.Stall stall && convoy.Stock > 0)
                    trade.OpenTruck(stall, player.Position, "Camión: " + convoy.Cargo.Name, () => convoy.Stock,
                        () => convoy.Stock--, () => convoy.Stopped && convoy.Body != null);
                else GTA.UI.Notification.Show(convoy.Cargo.Stall == null ? "Llevan gente, no mercancía." : "Ya no le queda nada que vender.");
                return true;
            }
            return false;
        }

        private static Convoy Make(int route) => new Convoy(
            ConvoySettings.Routes[route % ConvoySettings.Routes.Length],
            ConvoySettings.Cargos[Spawn.Next(0, ConvoySettings.Cargos.Length)]);

        private void Travel(Convoy convoy, Ped player, RelationshipGroup group, float seconds)
        {
            if (convoy.Wrecked) return;
            convoy.Advance(ConvoySettings.VirtualSpeed * seconds);
            if (convoy.At.DistanceTo2D(player.Position) > ConvoySettings.ShowAt) return;
            if (!Place(convoy, player, out var road, out var heading)) return;
            convoy.Body = ConvoyBody.Create(convoy.Cargo, road, heading, group, _corridors, _occupancy);
            convoy.Waiting = convoy.Body == null ? "cargando modelos" : null;
            convoy.Body?.Drive(convoy.Aim);
        }

        // En su punto de la ruta o, si ahí no puede, algo más adelante o atrás por la carretera.
        private bool Place(Convoy convoy, Ped player, out Vector3 road, out float heading)
        {
            road = Vector3.Zero;
            heading = 0f;
            var way = convoy.Aim - convoy.At;
            way.Z = 0f;
            way.Normalize();
            foreach (float shift in Shifts)
            {
                if (!_roads.Open(convoy.At + way * shift, out road, out heading)) continue;
                double angle = heading * Math.PI / 180.0;
                if (way.X * -Math.Sin(angle) + way.Y * Math.Cos(angle) < 0) heading += 180f;
                // Cerca y delante de los ojos no; lejos o tapado, sí.
                if (!Spawn.Unseen(road, player.Position, 50f, 140f)) convoy.Waiting = "a la vista";
                else if (!_roads.Free(road, heading) || _corridors.Ahead(road, Roads.Along(heading), 60f) != null)
                    convoy.Waiting = "sin hueco";
                else return true;
            }
            convoy.Waiting = convoy.Waiting ?? "sin carretera";
            return false;
        }

        private void Run(Convoy convoy, Ped player, IReadOnlyList<Ped> threats)
        {
            var body = convoy.Body;
            if (!body.Destroyed) convoy.Follow(body.Position);
            else if (!convoy.Wrecked)
            {
                convoy.Wrecked = true;
                GTA.UI.Notification.Show($"Un transporte de {convoy.Cargo.Name.ToLower()} ha caído.");
                _replace.Add(Game.GameTime + ConvoySettings.ReplaceMs);
            }
            body.Update(convoy.Aim, threats);
            body.Follow(convoy.Aim);
            if (body.TakeBlocked() is Vector3 cut)
            {
                _roads.Close(cut);
                _planner.Learn(cut);
                body.Drive(convoy.Aim);
            }
            if (!convoy.Wrecked && !convoy.Stopped && convoy.At.DistanceTo2D(convoy.Target) < ConvoySettings.ArriveRadius)
            {
                convoy.Arrived();
                if (!convoy.Stopped) body.Drive(convoy.Aim);
            }
            if (convoy.Stopped) body.Hold();
            // Con cuerpo nunca salta de sitio: solo se retira lejos, o sin paso y sin que se vea.
            if (convoy.At.DistanceTo2D(player.Position) <= ConvoySettings.HideAt && !body.Retire) return;
            body.Delete();
            convoy.Body = null;
            if (convoy.Wrecked) _convoys.Remove(convoy);
        }
    }
}
