using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Convoys;
using UltimoRefugio.Memory;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Decor
{
    /// <summary>Orquestador del decorado: verifica los modelos y, con ellos, deja trabajar a las capas.</summary>
    internal sealed class DecorLayer
    {
        private const int SaltFlora = 0x0F10, SaltRubble = 0x0E5C, SaltBuildings = 0x0ED1, SaltRoad = 0x0A5F, SaltDebris = 0x0DB1, SaltHigh = 0x0B17, SaltTree = 0x0C3A, SaltVine = 0x0D77, SaltMeadow = 0x0A9D, SaltChaos = 0x0C91;

        public int Live => _streamer.Live;
        public int LiveBy(char kind) => _streamer.LiveBy(kind);
        /// <summary>Piezas lejanas aún por asentar.</summary>
        public int FarLive => _streamer.SettlePending;

        private static int MeadowPer => UltimoRefugio.Diagnostics.Switches.On("topes_nuevos") ? DecorSettings.MeadowPerCell : 150;

        private readonly DecorModels _models;
        private readonly ModelProbe _probe;
        private readonly DecorStreamer _streamer;
        private readonly string _partida;
        private readonly RoadGraph _roads;

        public DecorLayer(RoadGraph roads, ForgottenZones zones, Layout layout, Jams jams, ParkingSlots slots, DockBook docks, string modFolder)
        {
            _roads = roads;
            _partida = Path.Combine(modFolder, "partida");
            string modelsPath = Path.Combine(_partida, "modelos.txt");
            _models = new DecorModels(modelsPath);
            _probe = new ModelProbe(modelsPath, _models.Load);
            _models.Load();
            var clearance = new RoadClearance(roads);
            var rules = new DistrictRules();
            var flora = new FloraPlanner();
            var rubble = new RubblePlanner();
            var grime = new GrimePlanner();
            var growth = new RoadGrowthPlanner();
            var highGrowth = new HighwayGrowthPlanner();
            var debris = new RoadDebrisPlanner();
            var trees = new TreeGrowthPlanner();
            var vines = new VineGrowthPlanner(_models);
            var meadow = new MeadowPlanner();
            var chaos = new HighwayChaosPlanner();
            var sites = new BuildingSites(Path.Combine(modFolder, "edificios.json"));
            var siteRules = new SiteRules(jams.Near, (p, r) => slots.Near(p, r).Any(),
                (p, r) => layout.Pieces.Any(q => q.DistanceTo2D(p) < r), () => docks.All.Select(d => new Vector3(d.x, d.y, d.z)));
            _streamer = new DecorStreamer(new PropPlacer(_models, layout), siteRules.Allowed);
            float half = DecorSettings.Cell / 2f;
            // Caos de autopista: capa propia, con su tope por celda y de vivas, para no quitar presupuesto a las demás.
            var chaosSource = Grid('x', DecorSettings.ChaosCap, DecorSettings.ShowRubble, () => DecorSettings.Chaos && DecorSettings.Rubble, (cx, cy) =>
                _models.Ready ? chaos.Plan(cx, cy, Seeded(zones, cx, cy, SaltChaos), clearance) : null);
            chaosSource.LiveCap = DecorSettings.ChaosLiveCap;
            chaosSource.Reserve = DecorSettings.ChaosReserve;
            chaosSource.First = true;
            _streamer.Add(chaosSource);
            _streamer.Add(Grid('f', DecorSettings.MaxPerCell, DecorSettings.ShowGrass, () => DecorSettings.Flora, (cx, cy) =>
            {
                var center = CellCenter(cx, cy);
                return _models.Ready ? flora.Plan(cx, cy, Seeded(zones, cx, cy, SaltFlora), rules.For(center), clearance) : null;
            }));
            _streamer.Add(Grid('e', DecorSettings.MaxPerCell, DecorSettings.ShowRubble, () => DecorSettings.Rubble, (cx, cy) =>
            {
                var center = CellCenter(cx, cy);
                return _models.Ready ? rubble.Plan(cx, cy, Seeded(zones, cx, cy, SaltRubble), rules.For(center), clearance) : null;
            }));
            _streamer.Add(Grid('r', DecorSettings.MaxPerCell, DecorSettings.ShowGrass, () => DecorSettings.RoadGrowth, (cx, cy) =>
            {
                var center = CellCenter(cx, cy);
                return _models.Ready ? growth.Plan(cx, cy, Seeded(zones, cx, cy, SaltRoad), rules.For(center), clearance) : null;
            }));
            _streamer.Add(Grid('h', DecorSettings.MaxPerCell, DecorSettings.ShowGrass, () => DecorSettings.RoadGrowth, (cx, cy) =>
            {
                var center = CellCenter(cx, cy);
                return _models.Ready ? highGrowth.Plan(cx, cy, Seeded(zones, cx, cy, SaltHigh), rules.For(center), clearance) : null;
            }));
            _streamer.Add(Grid('d', DecorSettings.MaxPerCell, DecorSettings.ShowRubble, () => DecorSettings.Rubble, (cx, cy) =>
            {
                var center = CellCenter(cx, cy);
                return _models.Ready ? debris.Plan(cx, cy, zones.Seed ^ SaltDebris, rules.For(center), clearance) : null;
            }));
            var treeSource = Grid('t', DecorSettings.MaxPerCell, (UltimoRefugio.Diagnostics.Switches.On("arboles_lejos") ? DecorSettings.ShowTree : DecorSettings.Show), () => DecorSettings.Trees, (cx, cy) =>
            {
                var center = CellCenter(cx, cy);
                return _models.Ready ? trees.Plan(cx, cy, Seeded(zones, cx, cy, SaltTree), rules.For(center), clearance) : null;
            });
            treeSource.LiveCap = DecorSettings.TreeCap;
            treeSource.CapKind = DecorKind.Tree;
            treeSource.Thin = true;
            _streamer.Add(treeSource);
            var meadowSource = Grid('m', MeadowPer, DecorSettings.ShowGrass, () => DecorSettings.Meadows, (cx, cy) =>
            {
                var center = CellCenter(cx, cy);
                return _models.Ready ? meadow.Plan(cx, cy, Seeded(zones, cx, cy, SaltMeadow), zones.Seed ^ SaltMeadow, rules.For(center), clearance, MeadowPer) : null;
            });
            // Sublímite dentro del tope global MaxProps: la pradera ya no queda fuera de la cuenta.
            meadowSource.LiveCap = DecorSettings.MeadowCap;
            _streamer.Add(meadowSource);
            _streamer.Add(Grid('v', DecorSettings.MaxPerCell, DecorSettings.ShowRubble, () => DecorSettings.Vines, (cx, cy) =>
            {
                var center = CellCenter(cx, cy);
                return _models.Ready ? vines.PlanCell(cx, cy, Seeded(zones, cx, cy, SaltVine), rules.For(center), clearance) : null;
            }));
            _streamer.Add(new DecorSource
            {
                Kind = 'w', Cap = DecorSettings.MaxPerBuilding, Enabled = () => DecorSettings.Vines, Forget = DecorSettings.ShowRubble + 80f,
                Near = focus => Enumerable.Range(0, sites.All.Count)
                    .Where(i => new Vector3(sites.All[i].x, sites.All[i].y, 0f).DistanceTo2D(focus) < DecorSettings.ShowRubble + sites.All[i].radio).Select(i => (i, 0)),
                Center = (i, _) => new Vector3(sites.All[i].x, sites.All[i].y, 0f),
                Plan = (i, _) => _models.Ready ? vines.PlanSite(sites.All[i], Seeded(zones, i, 0, SaltVine), clearance) : null,
            });
            _streamer.Add(new DecorSource
            {
                Kind = 'b', Cap = DecorSettings.MaxPerBuilding, Enabled = () => DecorSettings.Buildings,
                Near = focus => Enumerable.Range(0, sites.All.Count)
                    .Where(i => new Vector3(sites.All[i].x, sites.All[i].y, 0f).DistanceTo2D(focus) < DecorSettings.ShowRubble + sites.All[i].radio).Select(i => (i, 0)),
                Center = (i, _) => new Vector3(sites.All[i].x, sites.All[i].y, 0f),
                Plan = (i, _) => _models.Ready ? grime.Plan(sites.All[i], Seeded(zones, i, 0, SaltBuildings), clearance) : null,
            });
        }

        private static Vector3 CellCenter(int cx, int cy) =>
            new Vector3((cx + 0.5f) * DecorSettings.Cell, (cy + 0.5f) * DecorSettings.Cell, 0f);

        private static Random Seeded(ForgottenZones zones, int cx, int cy, int salt) =>
            new Random(zones.Seed ^ cx * 73856093 ^ cy * 19349663 ^ salt);

        private static DecorSource Grid(char kind, int cap, float show, Func<bool> enabled, Func<int, int, List<DecorSpot>> plan) => new DecorSource
        {
            Kind = kind, Cap = cap, Enabled = enabled, Plan = plan, Center = CellCenter, Forget = show + 80f,
            Near = focus =>
            {
                int reach = (int)(show / DecorSettings.Cell) + 1;
                int cx = (int)Math.Floor(focus.X / DecorSettings.Cell), cy = (int)Math.Floor(focus.Y / DecorSettings.Cell);
                return Enumerable.Range(cx - reach, reach * 2 + 1).SelectMany(x => Enumerable.Range(cy - reach, reach * 2 + 1).Select(y => (x, y)))
                    .Where(c => CellCenter(c.x, c.y).DistanceTo2D(focus) < show + DecorSettings.Cell / 2f);
            },
        };

        public void Update(Ped player)
        {
            if (!_models.Ready)
            {
                if (!_probe.Running) _probe.Start(DecorCatalog.All);
                _probe.Update();
                return;
            }
            _streamer.Update(player);
        }

        public string Cycle()
        {
            DecorSettings.Cycle();
            return DecorSettings.State();
        }

        public string Reprobe()
        {
            _streamer.Clear();
            _models.Forget();
            return "Decorado: verificando modelos";
        }

        public string Capture(Vector3 at)
        {
            Directory.CreateDirectory(_partida);
            File.AppendAllText(Path.Combine(_partida, "edificios-capturados.txt"),
                string.Format(CultureInfo.InvariantCulture, "{0:0.0};{1:0.0};{2:0.0}{3}", at.X, at.Y, at.Z, Environment.NewLine));
            return $"Edificio anotado ({at.X:0}, {at.Y:0})";
        }

        /// <summary>Lo vivo y lo que tarda, para rendimiento.txt; reinicia el peor tiempo.</summary>
        public string Report()
        {
            string line = $"decor={_streamer.Live}({_streamer.LiveBy('f')}/{_streamer.LiveBy('e')}/{_streamer.LiveBy('b')})"
                + $" decor_ms={_streamer.AvgMs:0.00}/{_streamer.WorstMs:0.00} capas={(DecorSettings.Flora ? "f" : "")}{(DecorSettings.Rubble ? "e" : "")}{(DecorSettings.Buildings ? "b" : "")}{(DecorSettings.RoadGrowth ? "r" : "")}"
                + $" calle={_streamer.LiveBy('r')} moviles={_streamer.Mobiles} calle_autopista={_streamer.LiveBy('h')} destrozo={_streamer.LiveBy('d')} caos={_streamer.LiveBy('x')}"
                + $" arboles={_streamer.LiveKindBy('t', DecorKind.Tree)} carcasas={_streamer.LiveKind(DecorKind.Wreck)} lianas={_streamer.LiveBy('v') + _streamer.LiveBy('w')}"
                + $" pradera={_streamer.LiveBy('m')} pradera_descartes={MeadowStats.Discards} asentados={_streamer.Settled} reapoyados={_streamer.Regrounded} pendientes={_streamer.SettlePending}"
                + $" tramos_ligero={DebrisStats.Light} tramos_medio={DebrisStats.Medium} tramos_denso={DebrisStats.Dense} descartes_hueco={DebrisStats.GapDiscards}";
            var player = Game.Player.Character.Position;
            var cells = _streamer.CellsNear('x', player, 250f);
            line += $" caos_celdas={cells.Total}/{cells.Empty} caos_pend={_streamer.PendingVisible('x', player, Outlook.Focus(Game.Player.Character))} caos_reserva={_streamer.Reserved}"
                + $" coches_vivos={ScenicCars.Live} coches_espera={ScenicCars.Waiting} coches_sitios={ScenicCars.Pending} coches_rechazados={ScenicCars.Rejected} puentes={_roads.Bridged}";
            _streamer.ResetWorst();
            return line;
        }

        public void Remember(System.Func<GTA.Prop, string, bool> adopt, System.Func<string, bool> taken) => _streamer.Remember(adopt, taken);

        public void Clear() => _streamer.Clear();
    }
}
