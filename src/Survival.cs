using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.UI;
using UltimoRefugio.Audio;
using UltimoRefugio.Camps;
using UltimoRefugio.Character;
using UltimoRefugio.Menus;
using UltimoRefugio.People;
using UltimoRefugio.Config;
using UltimoRefugio.Events;
using UltimoRefugio.Huds;
using UltimoRefugio.Vehicles;
using UltimoRefugio.Memory;
using UltimoRefugio.Infected;
using UltimoRefugio.Refuges;
using UltimoRefugio.Resources;
using UltimoRefugio.Bag;
using UltimoRefugio.Rivals;
using UltimoRefugio.Saves;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio
{
    /// <summary>Compone los sistemas de la partida y marca su orden de actualización.</summary>
    internal sealed class Survival
    {
        private const int FastIntervalMs = 100, SlowIntervalMs = 500, AutosaveMs = 180000, WorldVersion = 3, Revived = 60;

        private readonly NoiseSense _noise = new NoiseSense();
        private readonly NoiseRadar _noiseRadar = new NoiseRadar();
        private readonly ZombieBlips _zombieBlips = new ZombieBlips();
        private readonly Civilization _civilization = new Civilization();
        private readonly Atmosphere _atmosphere = new Atmosphere();
        private readonly Shops _shops = new Shops();
        private readonly Barricades _barricades;
        private readonly Gates _gates = new Gates();
        private readonly ForgottenZones _forgotten = new ForgottenZones();
        private readonly Ruins _ruins;
        private readonly Jams _jams;
        private readonly Layout _layout;
        private readonly ParkingSlots _slots;
        private readonly ParkedCars _cars;
        private readonly Inventory _inventory = new Inventory();
        private readonly Community _community = new Community();
        private readonly Mixer _mixer;
        private readonly ZombieVoices _voices;
        private readonly Soundtrack _music;
        private readonly Horde _horde;
        private readonly HordeSpawner _spawner;
        private readonly Population _population;
        private readonly Diagnostics.TickTimer _timer;
        private readonly Outposts _outposts;
        private readonly Companions _companions;
        private readonly Alarm _alarm;
        private readonly Factions _factions = new Factions();
        private readonly Civilians _civilians = new Civilians();
        private readonly Sentries _sentries = new Sentries();
        private readonly Snipers _snipers = new Snipers();
        private readonly RefugeeCamps _refugees;
        private readonly Fortifications _walls;
        private readonly NamedSurvivors _people;
        private readonly Conversation _talk;
        private readonly Scavenging _scavenging;
        private readonly Searching _searching;
        private readonly Needs _needs;
        private readonly Fuel _fuel;
        private readonly VehicleDamage _damage = new VehicleDamage();
        private readonly SurvivalHud _hud;
        private readonly Refuge _refuge;
        private readonly Nests _nests;
        private readonly CampGuards _campGuards = new CampGuards();
        private readonly Chatter _chatter = new Chatter();
        private readonly Interiors.Entrances _entrances;
        private Interiors.InteriorPopulation _indoorHorde;
        private readonly Strongholds _strongholds;
        private readonly Closet _closet = new Closet();
        private readonly Backpack _backpack;

        private readonly Census _census;
        private readonly Corridors _corridors = new Corridors();
        private readonly Convoys.Traffic _traffic;
        private readonly Convoys.Blockades _blockades;
        private Convoys.DockBook _docks;
        private readonly UltimoRefugio.Decor.DecorLayer _decor;
        private readonly Diagnostics.PerfLog _perf;

        public UltimoRefugio.Decor.DecorLayer Decor => _decor;
        private readonly Events.BanditBlips _banditBlips = new Events.BanditBlips();
        private readonly Outbreak.SettlementStreamer _streamer = new Outbreak.SettlementStreamer();
        private readonly Convoys.DockPost _dockPosts = new Convoys.DockPost();
        private readonly Convoys.DockBlips _dockBlips = new Convoys.DockBlips();
        private readonly Diagnostics.DebugRoutes _routes = new Diagnostics.DebugRoutes();
        private readonly Diagnostics.DebugDensity _density = new Diagnostics.DebugDensity();
        public Diagnostics.DebugMap DebugMap { get; }
        public BagMenu Bag { get; }
        public Vehicles.Headlights Headlights { get; } = new Vehicles.Headlights();
        private readonly Emergencies _emergencies;
        private readonly Encounters _encounters;
        private readonly SaveFile _save;
        private readonly PlayerSnapshot _snapshot;
        private readonly PedModels _models = new PedModels();
        private readonly Wardrobe _wardrobe = new Wardrobe();
        private readonly Look _look = new Look();
        private readonly Creator _creator;
        private bool _chooseLook;
        private readonly LoadingGate _loading = new LoadingGate();
        private readonly LoadingFreeze _freeze = new LoadingFreeze();
        private readonly string _reportPath;
        private int _nextReport;
        private int _nextFast, _nextSlow, _nextAutosave;

        public Survival(SaveFile save, string soundFolder)
        {
            _mixer = new Mixer(soundFolder);
            _voices = new ZombieVoices(_mixer);
            _music = new Soundtrack(_mixer, System.IO.Path.Combine(soundFolder, "music"));
            _save = save;
            var world = System.IO.Path.Combine(soundFolder, "partida");
            var grounding = new Grounding(System.IO.Path.Combine(world, "suelo.txt"));
            _layout = new Layout(_forgotten, System.IO.Path.Combine(world, "decorado.json"), grounding);
            _layout.Lanes = new Scenario.RouteLanes();
            Memory.ObjectCatalog.Start(System.IO.Path.Combine(world, "objetos.json"));
            _jams = new Jams(_forgotten, _layout, _corridors);
            _ruins = new Ruins(_forgotten, _jams, _layout);
            _barricades = new Barricades(_layout, _corridors);
            _walls = new Fortifications(_layout);
            _reportPath = System.IO.Path.Combine(soundFolder, "objetos.txt");
            PropKeeper.LoadHeights(System.IO.Path.Combine(soundFolder, "alturas.txt"));
            var factions = _factions;
            _timer = new Diagnostics.TickTimer(System.IO.Path.Combine(soundFolder, "tiempos.txt"));
            var roads = Convoys.RoadGraph.Start(System.IO.Path.Combine(soundFolder, "carreteras.txt"));
            Zones.Roads = new RoadCover(roads);
            _blockades = new Convoys.Blockades(System.IO.Path.Combine(world, "cortes.json"), System.IO.Path.Combine(world, "coches.json"), _layout, roads);
            _docks = new Convoys.DockBook(System.IO.Path.Combine(world, "muelles.json"), System.IO.Path.Combine(world, "coches.json"), roads, _blockades, _layout);
            _traffic = new Convoys.Traffic(new Convoys.RoadSense(() => _layout.Pieces, (p, r) => _slots != null && _slots.Near(p, r).Any()), _corridors,
                new Convoys.Planner(roads, _blockades, _docks,
                    (owner, plan) =>
                    {
                        // La ruta de un transporte queda libre de ruinas: lo guardado se quita y lo nuevo no se pone.
                        _layout.Lanes.Replace(owner, plan);
                        _layout.CarveAll("ruin", plan);
                    }),
                new Convoys.Occupancy(() => _layout.Pieces));
            var census = _census = new Census();
            DebugMap = new Diagnostics.DebugMap(System.IO.Path.Combine(soundFolder, "depurar.txt"));
            Diagnostics.StuckLog.Path = System.IO.Path.Combine(soundFolder, "atascos.txt");
            Diagnostics.StuckLog.TracePath = System.IO.Path.Combine(soundFolder, "traza.txt");
            _horde = new Horde(factions, _noise, _damage, census);
            _indoorHorde = new Interiors.InteriorPopulation(_horde);
            _atmosphere.Look = new NightLook(System.IO.Path.Combine(soundFolder, "noche.txt"));
            _entrances = new Interiors.Entrances(site =>
            {
                _indoorHorde.Fill(site);
                _atmosphere.Jump();
            }, () => _atmosphere.Jump());
            _spawner = new HordeSpawner(_horde);
            _population = new Population(census, _horde, new Bodies(_models),
                new CensusFile(System.IO.Path.Combine(world, "poblacion.txt")));
            _outposts = new Outposts(factions);
            _companions = new Companions(_community, factions);
            _alarm = new Alarm(_outposts, factions, _community);
            var sites = new SiteMemory(System.IO.Path.Combine(soundFolder, "partida", "sitios.txt"));
            _refugees = new RefugeeCamps(_inventory, _factions, sites);
            _outposts.Sites = sites;
            _people = new NamedSurvivors(factions);
            _talk = new Conversation(_inventory, _community);
            _scavenging = new Scavenging(_inventory, _community);
            // Botín de interior: sin icono de zona en el mapa.
            for (int i = 0; i < Interiors.InteriorSites.All.Count; i++)
            {
                var site = Interiors.InteriorSites.All[i];
                _scavenging.AddZone(1000 + i, new LootZone(site.Loot, site.Inside.X, site.Inside.Y, site.Inside.Z, true));
            }
            _searching = new Searching(_inventory, _community);
            _needs = new Needs(_inventory, _community);
            _fuel = new Fuel(_inventory);
            _hud = new SurvivalHud(_inventory, _needs, _community);
            _snapshot = new PlayerSnapshot(_fuel, _damage);
            _creator = new Creator(_wardrobe);
            _strongholds = new Strongholds(_factions, new Rivals.Settlement.Towns(_refugees.Trade, _inventory,
                () => _refugees.Centers, () => _walls.Enclosures, System.IO.Path.Combine(world, "pueblo.txt"),
                (from, to) => _refugees.Retarget(from, to)));
            _backpack = new Backpack(_inventory, _closet);
            Bag = new BagMenu(_backpack, new ItemActions(_inventory, _needs, _closet));
            _slots = new ParkingSlots(System.IO.Path.Combine(soundFolder, "plazas.txt"),
                System.IO.Path.Combine(world, "coches.json"), _forgotten);
            _cars = new ParkedCars(_fuel, _damage, _forgotten, _slots, grounding);
            // Nada aparece bajo un camión y su escolta: un camión mide veinte metros.
            System.Func<GTA.Math.Vector3, bool> underTruck = p => _traffic.Bodies.Any(b => b.DistanceTo2D(p) < 28f);
            _layout.Avoid = underTruck;
            _cars.Avoid = underTruck;
            _decor = new UltimoRefugio.Decor.DecorLayer(roads, _forgotten, _layout, _jams, _slots, _docks, soundFolder);
            _perf = new Diagnostics.PerfLog(System.IO.Path.Combine(world, "rendimiento.txt"),
                () => "layout_vivos=" + _layout.LiveCount + " " + _decor.Report());
            _refuge = new Refuge(_inventory, _community);
            _nests = new Nests(_inventory, _community, _horde);
            _emergencies = new Emergencies(_community, _inventory, _horde, _noise, _refuge);
            _encounters = new Encounters(factions, _noise);
        }

        /// <param name="resume">Solo al entrar al juego: devuelve al jugador a donde guardó.</param>
        public void Start(Ped player, bool resume, bool afterDeath = false)
        {
            var data = _save.Read();
            // Tras morir no se vuelve rodeado: si no, el guardado puede ser una trampa sin salida.
            if (afterDeath) data.Remove("zombies");
            // La semilla fija cómo es el mundo de esta partida.
            int seed = SaveFile.Number(data, "seed", 0);
            // Si cambian las reglas del mundo se reparte de nuevo; el progreso se conserva.
            if (SaveFile.Number(data, "world", 0) != WorldVersion)
            {
                seed = 0;
                foreach (var key in new[] { "cars", "incar" }) data.Remove(key);
            }
            _forgotten.Seed = seed != 0 ? seed : System.Environment.TickCount | 1;
            _layout.Load();
            _blockades.Load(_forgotten.Seed);
            _dockPosts.Clear();
            _banditBlips.Clear();
            _noiseRadar.Clear();
            _zombieBlips.Clear();
            _dockBlips.Clear();
            Diagnostics.StuckLog.Add(Game.Player.Character.Position, $"muelles: {Convoys.DockBlips.Purge()} iconos huérfanos de recargas anteriores borrados");
            Convoys.Convoy.HasDock = (route, side) => _docks.Pick(route, side) != null;
            _docks.Load(_forgotten.Seed);
            _population.Load(_forgotten.Seed);
            GameLoader.Load(data, _inventory, _needs, _community, _refuge, _nests);
            _snapshot.Keep(data);
            if (afterDeath)
            {
                _needs.Food = System.Math.Max(_needs.Food, Revived);
                _needs.Water = System.Math.Max(_needs.Water, Revived);
            }
            // Sin personaje elegido (partida nueva) se abre el creador al terminar la carga.
            _chooseLook = !_look.Load(data.TryGetValue("look", out var saved) ? saved : null);
            if (!_chooseLook) _wardrobe.Wear(_look);
            player = Game.Player.Character;
            if (resume)
            {
                // En negro antes de mover al jugador, para que no se vea el salto.
                Screen.FadeOut(300);
                Script.Wait(350);
                _snapshot.Restore(player, data);
                if (afterDeath) Game.Player.Character.Health = Game.Player.Character.MaxHealth;
            }
            _closet.Load(SaveFile.List(data, "ropa"), SaveFile.List(data, "puesto"), Game.Player.Character);
            _cars.Load(SaveFile.List(data, "cars"), data.TryGetValue("incar", out var ride) ? ride : null);
            // Una partida recién creada se guarda enseguida para no perder su reparto.
            _nextAutosave = Game.GameTime + (seed == 0 ? 15000 : AutosaveMs);
            // Se llena la zona con la pantalla en negro para que nada aparezca a la vista.
            _models.Preload();
            _loading.Begin();
            _outposts.Mark();
            _refugees.Mark();
            _people.Mark();
            _talk.Restore(SaveFile.List(data, "favors"));
            _people.Restore(SaveFile.List(data, "people"));
            _outposts.Restore(SaveFile.List(data, "losses"));
            _fuel.Restore(SaveFile.List(data, "stations"));
            _refugees.Restore(SaveFile.List(data, "services"));
            _fuel.Mark();
            _scavenging.Restore(SaveFile.List(data, "looted"));
            _scavenging.Mark();
            _nests.Mark();
            _strongholds.Restore(SaveFile.List(data, "bandos").ToList());
            _strongholds.Mark();
            // Partida sin semilla (nueva o antigua): se apunta ya para que no cambie.
            if (seed == 0) Persist();
            Notification.Show("Último Refugio. ~INPUT_CONTEXT~ actuar. Ayuda y controles: H o cruceta arriba.");
        }

        /// <summary>Un personaje propio se da por muerto antes de morir de verdad.</summary>
        public bool Downed(Ped player) => Wardrobe.IsCustom && !_creator.IsOpen && player.Health <= Wardrobe.Floor;

        /// <summary>El creador ocupa la pantalla y los controles.</summary>
        public bool Creating => _creator.IsOpen;

        public void Customize()
        {
            // El cuerpo cambia: los compañeros se vuelven a unir al nuevo.
            _companions.Clear();
            _creator.Open(_look);
        }

        /// <summary>La conversación ocupa los controles.</summary>
        public bool Talking => _talk.IsOpen || _refugees.Trade.IsOpen || _refugees.Rest.Busy;

        /// <summary>Lo de cada fotograma; lo llama <see cref="Menus.FrameOverlay"/> aunque el mod esté esperando.</summary>
        private void DrawFrame()
        {
            var player = Game.Player.Character;
            _civilization.ApplyEveryFrame(_creator.IsOpen ? 0 : _alarm.Stars);
            if (_creator.IsOpen || player.IsDead) return;
            _strongholds.Towns.Glow(player);
            DebugMap.Draw();
            if (DebugMap.On)
            {
                Diagnostics.DebugLines.Draw(player.Position, _corridors, _traffic.All);
                _density.Draw(player.Position);
            }
            int camps = CampLights.Draw(player, _walls.Enclosures, LitPoints()) + SettlementLights.Draw(player, _blockades.Sites);
            int docks = _dockPosts.DrawLights();
            if (Game.GameTime >= _nextLightLog)
            {
                _nextLightLog = Game.GameTime + 60000;
                Diagnostics.StuckLog.Add(player.Position, $"luces: dibujadas={camps} muelles={docks} hora={World.CurrentTimeOfDay.Hours} recintos={_walls.Enclosures.Count()} refugio={_refuge.Position.HasValue} campamentos de refugiados={_refugees.Centers.Count()}");
            }
            Convoys.StopCounter.Draw(player, _traffic.All);
            _freeze.Update(player, _loading.Loading, !Screen.IsFadedOut && !Screen.IsFadingIn, _horde.Members.Select(m => m.Ped));
            if (_loading.GroundReady && !_loading.Loading) _traffic.Frame();
            if (!_loading.Loading)
            {
                _runOver.Update(player, _horde.Members);
                _defenders.Update(player, _horde.Members.Select(m => m.Ped));
            }
            Headlights.Update(player);
            Torch.Draw(player);
            if (_loading.Loading || Screen.IsFadedOut || Screen.IsFadingOut) return;
            var ride = player.CurrentVehicle;
            _hud.Draw(_fuel.Current(player), ride == null ? (float?)null : _damage.Life(ride), _alarm.Banner);
            ShowPrompt(player);
        }

        private int _nextLightLog;
        private readonly Infected.RunOver _runOver = new Infected.RunOver();
        private readonly Survivors.Defenders _defenders = new Survivors.Defenders();

        // Sitios con luz propia que no son un recinto con muros: el refugio del jugador y los campamentos de refugiados.
        private IEnumerable<Vector3> LitPoints() => _refuge.Position.HasValue ? _refugees.Centers.Concat(new[] { _refuge.Position.Value }) : _refugees.Centers;

        public void Update(Ped player)
        {
            Menus.FrameOverlay.Show(DrawFrame);
            if (_creator.IsOpen)
            {
                if (_creator.Update())
                {
                    _closet.ForgetWorn();
                    SaveGame(Game.Player.Character, true);
                }
                return;
            }
            if (_talk.IsOpen && _talk.Update()) Persist();
            _refugees.Trade.Update(player);
            // Se guarda al levantarse, ya de día.
            if (_refugees.Rest.Update(player)) SaveGame(player, true);
            _noise.Listen(player);
            _noiseRadar.Update(player.Position, _noise.Reach);
            _zombieBlips.Update(_horde.Members, player.Position);
            _timer.Start();
            _music.Update(SafeZones.Contains(player.Position), player.IsShooting || player.IsInCombat);
            _fuel.UpdateEveryFrame(player);
            _nests.Strike(player);
            if (_loading.GroundReady)
            {
                _decor.Update(player);
                _perf.Sample();
                _timer.Mark("decorado");
            }
                        if (Game.GameTime >= _nextFast)
            {
                _nextFast = Game.GameTime + FastIntervalMs;
                _timer.Mark("cada fotograma");
                if (!_loading.Loading) _horde.Fight();
                _timer.Mark("golpes");
                Config.SafeZones.Home = _refuge.Position;
                bool calm = SafeZones.Contains(player.Position);
                _factions.Truce(calm);
                if (!_loading.Loading) _horde.Think(player);
                _timer.Mark("pensar (IA)");
                if (_loading.GroundReady && !Zones.Roads.Pending) _population.Update(player, _refuge.Position, _loading.Loading);
                _timer.Mark("poblacion");
                if (_loading.GroundReady && !_loading.Loading) _traffic.Drive();
                _timer.Mark("conducir camiones");
                // Con la pantalla aún en negro no gruñe nadie.
                if (!_loading.Loading && !Screen.IsFadedOut && !Screen.IsFadingIn) _voices.Update(_horde.Members, calm);
            }
            bool warming = _loading.Loading;
            bool nearbyReady = _ruins.Settled && _barricades.PendingVehicles(player.Position) == 0;
            bool loaded = _loading.Update(nearbyReady, _horde.Count, _population.LoadTarget);
            if (loaded) _population.Loaded();
            if (loaded && _chooseLook)
            {
                _chooseLook = false;
                Customize();
                return;
            }
            if (Game.GameTime < _nextSlow) return;
            _nextSlow = Game.GameTime + (warming ? FastIntervalMs : SlowIntervalMs);

            // No se autoguarda malherido: al morir se volvería a ese momento una y otra vez.
            if (Game.GameTime >= _nextAutosave && player.Health > Wardrobe.Floor + 50) SaveGame(player);
            _atmosphere.Apply(SafeZones.Contains(player.Position), Indoors.Is(player), Torch.IsOn(player));
            Interiors.DoorUnlocker.Update(player);
            Night.Announce();
            _horde.Reaction.Preload();
            _timer.Start();
            _civilization.Sweep(player);
            _shops.Sweep(player);
            GroundKeeper.Sweep(player);
            PropKeeper.Sweep();
            if (Game.GameTime >= _nextReport)
            {
                _nextReport = Game.GameTime + 3000;
                PropKeeper.Report(player.Position, _reportPath);
            }
            _timer.Mark("barridos");
            // Antes que nadie: otros sistemas borran la marca de quién les ha pegado.
            _alarm.Update(player, player.CurrentVehicle is Vehicle car && _barricades.IsMilitary(car));
            if (_loading.GroundReady)
            {
                _barricades.Update(player, warming);
                _gates.Update(player, _alarm.Active, _traffic.Bodies);
                _ruins.Update(player);
                _jams.Update(player);
                _layout.Update(player);
                _cars.Update(player);
                _outposts.Update(player, _walls.Enclosures);
                _streamer.Preload(player.Position);
                _refugees.Update(player);
                _streamer.Level(player.Position, _refugees.People.Concat(_campGuards.People).Concat(_outposts.Members).Concat(_strongholds.People));
                _walls.Update(player, _refugees.Centers);
                _campGuards.Update(_walls.Camps, _factions.Survivors);
                _people.Update(player);
                _strongholds.Update(player);
            }
            _timer.Mark("escenario y gente");
            var threats = SafeZones.Contains(player.Position)
                ? new List<Ped>() : _horde.Members.Select(m => m.Ped).ToList();
            _companions.Restore(player);
            _companions.Prune();
            _sentries.Update(_outposts.Members.Where(Outposts.IsSoldier).Concat(_people.Soldiers).Concat(_campGuards.People),
                threats, _factions.Survivors);
            _snipers.Update(_walls.Posts.Concat(_strongholds.Towns.Lookouts), threats, _factions.Survivors,
                _factions.Hostiles, _alarm.Active);
            _grenadiers.Update(_outposts.Members.Where(Outposts.IsSoldier).Concat(_people.Soldiers)
                    .Concat(_campGuards.People.Where(Outposts.IsSoldier))
                    .Select(p => (p, WeaponHash.Grenade)).Concat(_strongholds.Throwers),
                threats, _refugees.People.Concat(_campGuards.People)
                    .Concat(_outposts.Members).Concat(_strongholds.People).Concat(_people.Peds).Concat(_companions.Peds), player);
            _timer.Mark("soldados");
            var raiders = _encounters.People.Where(p => p.Exists() && !p.IsDead
                && (p.RelationshipGroup == _factions.Bandits || p.RelationshipGroup == _factions.Hostiles)).ToList();
            _banditBlips.Update(raiders);
            Convoys.Escort.Bandits = new HashSet<int>(raiders.Select(r => r.Handle));
            if (_loading.GroundReady && !warming) _traffic.Update(player, threats.Concat(raiders).ToList(), _factions.Escort);
            DebugMap.Update(player, _horde.Members, _census, _traffic.All);
            _density.Update(DebugMap.On && !Zones.Roads.Pending);
            _blockades.Update();
            _docks.Update();
            _dockBlips.Update(_docks.All);
            if (_loading.GroundReady && !warming) _dockPosts.Update(player.Position, _docks.All, _factions.Escort, threats);
            _routes.Update(DebugMap.On, player.Position, _blockades.All, _traffic.All);
            _timer.Mark("transportes");
            OpenSeason.Update(player);
            _timer.Mark("poder atacar");
            _civilians.Update(_refugees.Neighbours.Concat(_outposts.Members.Where(p => !Outposts.IsSoldier(p))),
                _people.Civilians, _horde.Members.Select(m => m.Ped), _factions.Survivors, _factions.Hostiles, _refugees.Centers);
            _timer.Mark("civiles");
            _forgotten.Update(player.Position, _scavenging);
            _scavenging.Update(player);
            _searching.Update(player);
            _timer.Mark("botin");
            _refuge.Update(player);
            _needs.Update(player);
            _nests.Update(player);
            _timer.Mark("nidos");
            _emergencies.Update(player);
            _timer.Mark("radio y refugio");
            if (!warming) _encounters.Update(player);
            _timer.Mark("encuentros");
                        _spawner.Convert(player, Zones.Quota(player.Position), _refuge.Position);
            _timer.Mark("peatones");
            _horde.Update(player, _outposts.Members.Concat(_companions.Peds).Concat(_traffic.Soldiers)
                .Concat(_encounters.People).Concat(_people.Peds).Concat(_strongholds.People).Concat(_campGuards.People).Concat(_refugees.People).ToList(), _traffic.Gunners);
            _timer.Mark("horda");
        }

        private readonly GateTest _gateTest = new GateTest();
        private readonly Grenadiers _grenadiers = new Grenadiers();

        public void TestGate(Ped player, bool switchKind)
        {
            if (!switchKind)
            {
                _gateTest.Next(player);
                return;
            }
            Config.CampMaterials.ThroughBus = !Config.CampMaterials.ThroughBus;
            _gateTest.Clear();
            // Los cercos se levantan de nuevo en la siguiente pasada.
            _walls.Clear();
            _campGuards.Clear();
            Screen.ShowSubtitle(Config.CampMaterials.ThroughBus ? "Entrada: autobús que se cruza" : "Entrada: paso entre dos autobuses", 5000);
        }

        public void NextNightLook()
        {
            if (_atmosphere.Look == null) return;
            Screen.ShowSubtitle(_atmosphere.Look.Next(), 6000);
            _atmosphere.Preview();
        }

        /// <summary>Deja como nuevo el vehículo que se ocupa o el que se tiene al lado.</summary>
        public void RepairVehicle(Ped player)
        {
            var vehicle = player.CurrentVehicle ?? World.GetClosestVehicle(player.Position, 5f);
            if (vehicle == null || !vehicle.Exists())
            {
                Screen.ShowSubtitle("No hay ningún vehículo que reparar.");
                return;
            }
            vehicle.IsPositionFrozen = false;
            vehicle.Repair();
            vehicle.EngineHealth = 1000f;
            _damage.Reset(vehicle);
            Screen.ShowSubtitle("Vehículo reparado.");
        }

        public void Interact(Ped player)
        {
            if (Talking) return;
            if (_people.InReach(player) is var (person, ped))
            {
                _talk.Open(person, ped);
                return;
            }
            var survivor = Candidate(player);
            if (survivor != null && _outposts.Take(survivor)) _companions.Recruit(player, survivor);
            else if (_traffic.Use(player, _refugees.Trade)) { }
            else if (_refugees.Use(player, v => { _damage.Reset(v); _fuel.Set(v, 100f); })) { }
            else if (_strongholds.Towns.Use(player)) { }
            else if (_chatter.Talk(player, Townsfolk, _campGuards.People.Concat(_strongholds.Towns.Escorts), _horde.Members.Select(m => m.Ped))) return;
            else if (_nests.Burn(player)) { }
            else if (_entrances.Use(player)) { }
            else if (Full(player)) Notification.Show("Mochila llena: tira algo (tecla I o menú).");
            else if (_scavenging.InReach(player))
            {
                _scavenging.Loot(player);
                Garment(player, 25);
            }
            else if (_searching.Search(player, _backpack.Free(player))) Garment(player, 35);
            else _fuel.Refuel(player);
            Persist();
        }

        /// <summary>Gente de los campamentos con la que se puede charlar.</summary>
        private System.Collections.Generic.IEnumerable<Ped> Townsfolk => _refugees.People.Concat(_campGuards.People)
            .Concat(_strongholds.Towns.Townsfolk);

        // Solo estorba la mochila llena cuando hay algo que coger.
        private bool Full(Ped player) =>
            (_scavenging.InReach(player) || _searching.Prompt != null) && _backpack.Free(player) == 0;

        private void Garment(Ped player, int percent)
        {
            if (_backpack.Free(player) > 0 && _closet.Find(player, percent) is string found)
                Notification.Show($"También encuentras ropa: {found}.");
        }

        public void PlaceRefuge(Ped player)
        {
            if (_horde.CountNear(player.Position, SurvivalSettings.RefugeClearRadius) > 0)
            {
                Notification.Show("Despeja la zona antes de fijar el refugio.");
                return;
            }
            _refuge.Place(player.Position, _refuge.Level);
            Persist();
            Notification.Show("Refugio establecido.");
        }

        public void UpgradeRefuge(Ped player)
        {
            Notification.Show(_refuge.Contains(player.Position) ? _refuge.Upgrade() : "Solo se mejora desde el refugio.");
            Persist();
        }

        /// <summary>Con mando: dentro del refugio lo mejora; fuera, lo fija ahí.</summary>
        public void HoldRefuge(Ped player)
        {
            if (_refuge.Contains(player.Position)) UpgradeRefuge(player);
            else PlaceRefuge(player);
        }

        public void SaveGame(Ped player, bool announce = false)
        {
            _nextAutosave = Game.GameTime + AutosaveMs;
            _snapshot.Capture(player);
            Persist();
            _population.Save();
            if (announce) Notification.Show("Partida guardada.");
        }

        /// <param name="player">El jugador si sigue libre y vivo; nulo conserva la última posición.</param>
        public void Stop(Ped player, bool undress = true)
        {
            if (player != null)
            {
                _snapshot.Capture(player);
            }
            Persist();
            Discard(undress);
        }

        /// <summary>Retira todo del mundo sin escribir la partida.</summary>
        public void Discard(bool undress = true)
        {
            Convoys.Loosen.RestoreAll();
            Menus.FrameOverlay.Hide();
            _loading.Cancel();
            _creator.Close();
            // Las misiones y la recarga necesitan el personaje de la historia.
            if (undress) _wardrobe.Undress();
            _models.Release();
            _music.Dispose();
            _mixer.Dispose();
            _population.Save();
            _traffic.Clear();
            DebugMap.Clear();
            _density.Clear();
            _routes.Clear();
            _horde.Clear();
            _entrances.Clear();
            _alarm.Calm();
            _outposts.Clear();
            _refugees.Clear();
            _snipers.Clear();
            _walls.Clear();
            _talk.Close();
            _people.Clear();
            _companions.Clear();
            _barricades.Clear();
            _gates.Clear();
            _ruins.Clear();
            _jams.Clear();
            // Al recargar en caliente, los iconos y el decorado de muelles de esta instancia no pueden quedar huérfanos.
            _dockPosts.Clear();
            _dockBlips.Clear();
            _banditBlips.Clear();
            _noiseRadar.Clear();
            _zombieBlips.Clear();
            _layout.Clear();
            _decor.Clear();
            _cars.Clear();
            _scavenging.Clear();
            _refuge.Clear();
            _nests.Clear();
            _campGuards.Clear();
            _strongholds.Clear();
            _emergencies.Clear();
            _encounters.Clear();
            _fuel.Clear();
            _civilization.Restore();
            _atmosphere.Restore();
        }

        private Ped Candidate(Ped player) => _companions.IsFull || _alarm.Active ? null
            : _outposts.Members.FirstOrDefault(p => p.Exists() && !p.IsDead
                && p.Position.DistanceTo(player.Position) < SurvivalSettings.InteractRadius);

        private void Persist() =>
            _save.Write(_inventory, _needs, _community, _refuge.Position, _refuge.Level, _nests.Burned, _snapshot.Lines.Concat(new[] { _scavenging.SaveLine, _talk.SaveLine, _cars.SaveLine, _cars.CurrentLine, _closet.SaveLine, _closet.WornLine, _strongholds.SaveLine, "seed=" + _forgotten.Seed, "world=" + WorldVersion,
                _people.SaveLine, _outposts.SaveLine, _fuel.SaveLine, _refugees.SaveLine })
                .Concat(_chooseLook ? new string[0] : new[] { "look=" + _look.Serialize() }));

        private void ShowPrompt(Ped player)
        {
            string fuel;
            if (Talking) return;
            if (_people.InReach(player) is var (person, _)) Screen.ShowHelpTextThisFrame($"Pulsa ~INPUT_CONTEXT~ para hablar con {person.Name}");
            else if (Candidate(player) != null) Screen.ShowHelpTextThisFrame("Pulsa ~INPUT_CONTEXT~ para reclutar");
            else if (_refugees.Prompt(player) is string service) Screen.ShowHelpTextThisFrame(service);
            else if (_strongholds.Towns.Prompt(player) is string town) Screen.ShowHelpTextThisFrame(town);
            else if (_chatter.CanTalk(player, Townsfolk)) Screen.ShowHelpTextThisFrame("Pulsa ~INPUT_CONTEXT~ para hablar");
            else if (_nests.InReach(player)) Screen.ShowHelpTextThisFrame("Pulsa ~INPUT_CONTEXT~ para quemar el nido");
            else if (_scavenging.InReach(player)) Screen.ShowHelpTextThisFrame("Pulsa ~INPUT_CONTEXT~ para saquear");
            else if (_searching.Prompt != null) Screen.ShowHelpTextThisFrame(_searching.Prompt);
            else if (_entrances.Prompt(player) is string door) Screen.ShowHelpTextThisFrame(door);
            else if ((fuel = _fuel.Prompt(player)) != null) Screen.ShowHelpTextThisFrame(fuel);
        }
    }
}
