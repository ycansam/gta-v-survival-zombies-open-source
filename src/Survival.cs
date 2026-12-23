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
    internal sealed partial class Survival
    {
        private const int FastIntervalMs = 100, SlowIntervalMs = 500, AutosaveMs = 180000, WorldVersion = 3, Revived = 60;

        private readonly NoiseSense _noise = new NoiseSense();
        private readonly Search.SearchSession _search;
        private readonly Stories.StoryLedger _stories = new Stories.StoryLedger();
        private readonly Events.Supply.SupplyEvents _supplies;
        private Resources.Exposure _exposure;
        private readonly UltimoRefugio.Weapons.JamControl _jam;
        private readonly NoiseRadar _noiseRadar = new NoiseRadar(BlipColor.Yellow, "Ruido: hasta aquí te oyen", 130);
        private readonly ZombieBlips _zombieBlips = new ZombieBlips();
        private readonly NoiseRadar _sightRadar = new NoiseRadar(BlipColor.Red, "Te ven hasta aquí", 70);
        private readonly Civilization _civilization = new Civilization();
        private readonly Atmosphere _atmosphere = new Atmosphere();
        private readonly Scenario.WeatherCycle _weather = new Scenario.WeatherCycle();
        private readonly Shops _shops = new Shops();
        private readonly Barricades _barricades;
        private readonly Gates _gates = new Gates();
        private readonly ForgottenZones _forgotten = new ForgottenZones();
        private readonly Ruins _ruins;
        private readonly Jams _jams;
        private readonly Layout _layout;
        private readonly ParkingSlots _slots;
        private readonly ParkedCars _cars;
        private readonly MovedThings _moved;
        private readonly PersonalCar _personal;
        private readonly ClaimTarget _claimTarget;
        private readonly FranklinCarRemover _franklinCar = new FranklinCarRemover();
        private readonly UltimoRefugio.Refuges.RefugeMaterials _refugeMaterials;
        private readonly UltimoRefugio.Refuges.RefugeRequirementsPanel _refugePanel = new UltimoRefugio.Refuges.RefugeRequirementsPanel();
        private readonly VehicleStorage _storage;
        private readonly CarWork _carWork;
        private readonly VehicleUpgrades _upgrades;
        private readonly VehicleUpgradeService _upgradeService;
        private readonly MaterialLedger _ledger;
        private readonly MadMaxShop _madShop;
        private readonly MadMaxMenu _madMenu;
        private readonly MadMaxWorkshop _madWorkshop;
        private readonly CarModsMenu _mods;
        private readonly Inventory _inventory = new Inventory();
        private readonly Community _community = new Community();
        private readonly Mixer _mixer;
        private readonly ZombieVoices _voices;
        private readonly Soundtrack _music;
        private readonly Horde _horde;
        private readonly HordeSpawner _spawner;
        private readonly Population _population;
        private readonly DeathRelief _relief;
        private readonly Diagnostics.TickTimer _timer;
        private readonly Outposts _outposts;
        private readonly Companions _companions;
        private readonly UltimoRefugio.Survivors.Hire.HireDialog _hireDialog;
        private readonly Companion.DogCompanion _dog;
        private readonly Alarm _alarm;
        private readonly Factions _factions = new Factions();
        private readonly Civilians _civilians = new Civilians();
        private readonly MeleeGuard _meleeGuard = new MeleeGuard();
        private readonly Sentries _sentries = new Sentries();
        private readonly Snipers _snipers = new Snipers();
        private readonly RefugeeCamps _refugees;
        private readonly CarSleep _carSleep;
        private readonly Fortifications _walls;
        private readonly NamedSurvivors _people;
        private readonly Conversation _talk;
        private readonly UltimoRefugio.Items.WorldItems _worldItems = new UltimoRefugio.Items.WorldItems();
        private readonly UltimoRefugio.Bag.Clothing.DamageGuard _damageGuard = new UltimoRefugio.Bag.Clothing.DamageGuard();
        private readonly Scavenging _scavenging;
        private readonly UltimoRefugio.Weapons.WorldWeapons _worldWeapons = new UltimoRefugio.Weapons.WorldWeapons();
        private readonly UltimoRefugio.Weapons.OneWeapon _oneWeapon;
        private readonly UltimoRefugio.Items.DeathDrops _deathDrops;
        private readonly UltimoRefugio.Items.AreaLoot _areaLoot;
        private readonly UltimoRefugio.Bunkers.Bunkers _bunkers;
        private readonly UltimoRefugio.Refuges.RefugeServices _refugeServices;
        private readonly UltimoRefugio.ExternalMaps.MapStreamer _externalMaps;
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
        private Enterables.EnterableSystem _enterables;
        private Interiors.Registry.InteriorWatch _interiorWatch;
        private readonly Interiors.Loot.InteriorLootState _interiorLootState = new Interiors.Loot.InteriorLootState();
        private Interiors.Loot.InteriorLoot _interiorLoot;
        private Containers.ContainerStore _containerStore;
        private Containers.InteriorContainers _containers;
        private Interiors.InteriorPopulation _indoorHorde;
        private readonly Strongholds _strongholds;
        private readonly Closet _closet = new Closet();
        private readonly SpecialPickup _pickup;
        private readonly Backpack _backpack;
        private readonly UltimoRefugio.Bag.BackpackGear _packGear;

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
        private readonly Diagnostics.DebugZones _zones = new Diagnostics.DebugZones();
        public Diagnostics.DebugMap DebugMap { get; }
        public BagMenu Bag { get; }
        /// <summary>Menú de registro: lo que hay en cadáveres, vehículos y cajas.</summary>
        public LootMenu Loot { get; }
        public CorpseMenu Corpse { get; }
        /// <summary>Maletero e interior de los coches, junto a la mochila.</summary>
        public StorageMenu Storage { get; }
        public Vehicles.Headlights Headlights { get; } = new Vehicles.Headlights();
        public Vehicles.EngineSwitch Engine { get; } = new Vehicles.EngineSwitch();
        /// <summary>Apaga o enciende el motor del vehículo que conduce el jugador.</summary>
        public void ToggleEngine(Ped player) => Engine.Toggle(player, _fuel.Current(player));
        private readonly Events.Rescue.RescueCall _rescue;
        private readonly Encounters _encounters;
        private readonly Campaign.CampaignHost _campaign;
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
        private int _nextFast, _nextSlow, _nextAutosave, _nextBelongings;
        private const int BelongingsMs = 20000;
        private bool _ready;

        public Survival(SaveFile save, string soundFolder)
        {
            _mixer = new Mixer(soundFolder);
            _voices = new ZombieVoices(_mixer);
            _music = new Soundtrack(_mixer, System.IO.Path.Combine(soundFolder, "music"));
            UltimoRefugio.Bag.ItemGlyphs.IconFolder = System.IO.Path.Combine(soundFolder, "icons");
            UltimoRefugio.Ui.UiKit.Folder = System.IO.Path.Combine(soundFolder, "ui");
            var wardrobeCsv = System.IO.Path.Combine(soundFolder, "ropa.csv");
            UltimoRefugio.Bag.Clothing.GarmentCatalog.File = System.IO.File.Exists(wardrobeCsv) ? wardrobeCsv : System.IO.Path.Combine(soundFolder, "ropa", "ropa.csv");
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
            Diagnostics.Breadcrumb.Begin(soundFolder);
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
            _relief = Zones.Relief = new DeathRelief(System.IO.Path.Combine(world, "muertes.txt"), Diagnostics.StuckLog.Trace);
            var census = _census = new Census();
            DebugMap = new Diagnostics.DebugMap(System.IO.Path.Combine(soundFolder, "depurar.txt"));
            Diagnostics.Discovery.Debug = () => DebugMap.On;
            DebugMap.Extra = () => new[]
            {
                $"[objetos] en el suelo {_worldItems.Count} (con prop {_worldItems.Live}) · armas {_worldWeapons.Count} · {_worldItems.RarityCounts}",
                $"[botín] celdas visitadas {_areaLoot.Cells} · búnkeres abiertos {_bunkers.Opened}/{Config.BunkerSites.All.Length}",
                _enterables == null ? "[sitios] no iniciado" : _enterables.Summary,
                _interiorWatch == null ? "[interior] no iniciado" : _interiorWatch.Summary,
                $"[mochila] {_inventory.Slots.Weight:0.#}/{_inventory.Slots.MaxWeight:0.#} kg · valor {_inventory.Wealth}",
                $"[gasolineras] conocidas {_fuel.Stations.All.Count} · quedan " + string.Join("/", _fuel.Stations.All.Take(6).Select(s => (int)s.Stock))
                    + $" l · tramo de reposición {Vehicles.GasStations.CurrentSlot()}",
            };
            Diagnostics.StuckLog.Path = System.IO.Path.Combine(soundFolder, "atascos.txt");
            Diagnostics.StuckLog.TracePath = System.IO.Path.Combine(soundFolder, "traza.txt");
            _horde = new Horde(factions, _noise, _damage, census);
            _indoorHorde = new Interiors.InteriorPopulation(_horde);
            _atmosphere.Look = new NightLook(System.IO.Path.Combine(soundFolder, "noche.txt"));
            _entrances = new Interiors.Entrances(site =>
            {
                _indoorHorde.Fill(site);
                _atmosphere.Jump();
            }, () => _atmosphere.Jump(), (player, site) => _enterables.EnterBorrowed(player, site.Name, site.Place, site.Infected));
            _enterables =new Enterables.EnterableSystem(System.IO.Path.Combine(soundFolder, "interiores.csv"), _worldItems, _indoorHorde, () => _atmosphere.Jump());
            _interiorWatch = new Interiors.Registry.InteriorWatch(new Interiors.Registry.InteriorProbe(),
                new Interiors.Registry.MloRegistry(soundFolder), new Interiors.Registry.DiscoveredFile(soundFolder));
            _ambientLighting = new Lighting.AmbientLighting(_interiorWatch, soundFolder);
            _interiorLoot = new Interiors.Loot.InteriorLoot(_worldItems, _interiorWatch, _interiorLootState,
                new Interiors.Loot.SpotFinder(new Interiors.Loot.MloLayout(soundFolder)),
                new Interiors.Loot.InteriorLootPlan(() => _forgotten.Seed), () => _enterables.CurrentId, () => _enterables.InRefuge,
                () => _enterables.CurrentPlace);
            _containerStore = new Containers.ContainerStore(() => _forgotten.Seed);
            _containers = new Containers.InteriorContainers(_containerStore);
            _interiorLoot.Entered += _containers.Enter;
            _interiorLoot.Left += _containers.Leave;
            UltimoRefugio.Items.LootRoller.WeaponAllowed = id => GTA.Native.Function.Call<bool>(GTA.Native.Hash.IS_WEAPON_VALID, id);
            Interiors.Loot.LootSelfTest.Run();
            _interiorWatch.Changed += w => Diagnostics.StuckLog.Trace($"[interior] {(w.Inside ? w.Name : "fuera")} tipo={w.Type} regla={w.Rule} hab={w.Room} handle={w.Handle}");
            _spawner = new HordeSpawner(_horde);
            _population = new Population(census, _horde, new Bodies(_models),
                new CensusFile(System.IO.Path.Combine(world, "poblacion.txt")));
            _outposts = new Outposts(factions);
            _companions = new Companions(_community, factions);
            _dog = new Companion.DogCompanion(_horde, factions, () => _refuge.Position);
            _alarm = new Alarm(_outposts, factions, _community);
            var sites = new SiteMemory(System.IO.Path.Combine(soundFolder, "partida", "sitios.txt"));
            _refugees = new RefugeeCamps(_inventory, _factions, sites);
            _carSleep = new CarSleep(_refugees.Rest, _horde);
            Camps.TradeMenu.Repaired = v => _damage.Reset(v);
            _outposts.Sites = sites;
            _people = new NamedSurvivors(factions);
            _talk = new Conversation(_inventory, _community);
            Config.LootTuning.Load(soundFolder);
            _scavenging = new Scavenging(_inventory, _community, _worldItems);
            _deathDrops = new UltimoRefugio.Items.DeathDrops();
            _searching = new Searching(_inventory, _community, _deathDrops);
            _oneWeapon = new UltimoRefugio.Weapons.OneWeapon(_worldWeapons, stack => _inventory.Slots.TryAdd(stack));
            _pickup = new SpecialPickup(_closet, _oneWeapon);
            _areaLoot = new UltimoRefugio.Items.AreaLoot(_worldItems, at => _horde.CountNear(at, Config.BalanceSettings.InfestedRadius));
            _bunkers = new UltimoRefugio.Bunkers.Bunkers(_worldItems, _worldWeapons);
            _needs = new Needs(_inventory, _community);
            _fuel = new Fuel(_inventory);
            _hud = new SurvivalHud(_inventory, _needs, _community);
            _snapshot = new PlayerSnapshot(_fuel, _damage) { IdOf = v => _cars.IdOf(v) };
            _creator = new Creator(_wardrobe, _dog.Preview);
            _strongholds = new Strongholds(_factions, new Rivals.Settlement.Towns(_refugees.Trade, _inventory,
                () => _refugees.Centers, () => _walls.Enclosures, System.IO.Path.Combine(world, "pueblo.txt"),
                (from, to) => _refugees.Retarget(from, to)));
            _packGear = new UltimoRefugio.Bag.BackpackGear(_inventory,
                new UltimoRefugio.Bag.BackpackMount(new UltimoRefugio.Bag.BackpackPlacements(soundFolder)));
            _backpack = new Backpack(_inventory, _closet, _packGear);
            Loot = new LootMenu(_backpack, _inventory, _worldItems, _pickup.Take, _pickup.CanTakeAll);
            Corpse = new CorpseMenu(_backpack, _inventory, _pickup.Take, _pickup.CanTakeAll);
            var unequip = new Unequip(_closet, _backpack);
            _containers.UseSafeKey = () => _inventory.Slots.Remove("safe_key", 1);
            Bag = new BagMenu(_backpack, new ItemActions(_inventory, _needs, _closet, _worldWeapons, _worldItems, _packGear, _oneWeapon) { RevealStash = () => _areaLoot.RevealHidden(), OpenSite = new Interiors.SiteKey(_worldItems).Use },
                new ItemOptions(_needs, _packGear, _backpack, unequip), unequip);
            _slots = new ParkingSlots(System.IO.Path.Combine(soundFolder, "plazas.txt"),
                System.IO.Path.Combine(world, "coches.json"), _forgotten);
            _cars = new ParkedCars(_fuel, _damage, _forgotten, _slots, grounding);
            _personal = new PersonalCar(_cars);
            _cars.Pinned = () => _personal.Id;
            _moved = new MovedThings(_cars, new MovedProps());
            _layout.HandOff = _moved.HandOff;
            _storage = new VehicleStorage(_cars, _community, _inventory, () => _forgotten.Seed, () => _personal.Id);
            _upgrades = new VehicleUpgrades();
            _cars.Upgraded = id => _upgrades.Armor(id) > 0 || _upgrades.Tint(id) > 0;
            _upgradeService = new VehicleUpgradeService(_personal, _upgrades, _damage);
            _damage.ArmorOf = _upgradeService.ArmorOf;
            _hud.ArmorOf = _upgradeService.ArmorOf;
            _ledger = new MaterialLedger(_inventory, PersonalCarBoxes);
            _hireDialog = new UltimoRefugio.Survivors.Hire.HireDialog(_ledger, HireSurvivor, DismissMember);
            _madShop = new MadMaxShop(_ledger, DeliverMadMax);
            _madMenu = new MadMaxMenu(_madShop, BuyMadMax);
            _madWorkshop = new MadMaxWorkshop(_madShop, () => _forgotten.Seed);
            _mods = new CarModsMenu(_upgradeService, _ledger, CarPaid, _madMenu.Open);
            _search = new Search.SearchSession();
            _search.Completed += Persist;
            _jam = new UltimoRefugio.Weapons.JamControl();
            _supplies = new Events.Supply.SupplyEvents(_stories);
            _carWork = new CarWork(_inventory, _cars, _damage, _storage, _mods, () => _personal.Id, _upgradeService.ArmorOf);
            Storage = new StorageMenu(_inventory, _pickup.Take, _pickup.CanTakeAll);
            // Nada aparece bajo un camión y su escolta: un camión mide veinte metros.
            System.Func<GTA.Math.Vector3, bool> underTruck = p => _traffic.Bodies.Any(b => b.DistanceTo2D(p) < 28f);
            _layout.Avoid = underTruck;
            _cars.Avoid = underTruck;
            _moved.Ignore = underTruck;
            _decor = new UltimoRefugio.Decor.DecorLayer(roads, _forgotten, _layout, _jams, _slots, _docks, soundFolder);
            _perf = new Diagnostics.PerfLog(System.IO.Path.Combine(world, "rendimiento.txt"),
                () => "layout_vivos=" + _layout.LiveCount + " " + _decor.Report());
            _refuge = new Refuge(_inventory, _community);
            _decor.Remember(_moved.AdoptMapProp, _moved.MapPropTaken);
            _claimTarget = new ClaimTarget(_cars, () => _personal.Id);
            _refugeMaterials = new UltimoRefugio.Refuges.RefugeMaterials(_inventory, PersonalCarBoxes);
            _externalMaps = new UltimoRefugio.ExternalMaps.MapStreamer(System.IO.Path.Combine(soundFolder, "mapas"))
            {
                Adopt = _moved.AdoptMapProp,
                Taken = _moved.MapPropTaken,
            };
            Scenario.ScenicCars.Avoid = underTruck;
            _refugeServices = new UltimoRefugio.Refuges.RefugeServices(_refuge, _refugees.Trade);
            _nests = new Nests(_inventory, _community, _horde, _noise, (stack, at) => _worldItems.Drop(stack, at));
            _nests.Changed += () => SaveBelongings(Game.Player.Character);
            _rescue = new Events.Rescue.RescueCall(new Events.Rescue.RescueSurvivor(() => factions.Survivors),
                new Events.Rescue.RescueShelters(() => _refuge.Position, () => _refugees.Sites),
                new Events.Rescue.RescueRewards(_inventory, _community, (stack, at) => _worldItems.Drop(stack, at)));
            _rescue.Changed += Persist;
            _encounters = new Encounters(factions, _noise);
            _campaign = Campaign.Stage.CampaignFactory.Create(factions, _horde, _noise, _mixer, _music, soundFolder, _inventory, _worldItems, _fuel, roads);
            Journal = new Journal.JournalPanel(new Journal.JournalBuilder(_campaign, _rescue, _talk));
        }

        /// <param name="resume">Solo al entrar al juego: devuelve al jugador a donde guardó.</param>
        public void Start(Ped player, bool resume, GTA.Math.Vector3? diedAt = null, Campaign.ResumeMark mission = null)
        {
            bool afterDeath = diedAt.HasValue;
            _diedAt = diedAt;
            var data = _save.Read();
            // Partida sin nada escrito: es nueva y la campaña empieza sola.
            _campaign.Load(data, data.Count == 0);
            // Muerto en plena misión: se vuelve donde empezó el paso, no donde se guardó.
            if (_campaign.Resume(mission)) PlayerSnapshot.MoveTo(data, mission);
            else PlayerSnapshot.TakeRide(data, _campaign.Loaded, resume);
            // Antes de vestir y restaurar nada: en una partida nueva no se hereda lo de la anterior.
            if (data.Count == 0) UltimoRefugio.Saves.FreshStart.Apply(player);
            // Partida nueva: no hereda las muertes de la que ocupara antes esa carpeta de mundo.
            if (data.Count == 0 && !afterDeath) _relief.Clear();
            // Tras morir no se vuelve rodeado: si no, el guardado puede ser una trampa sin salida.
            if (afterDeath) data.Remove("zombies");
            // La semilla fija cómo es el mundo de esta partida.
            int seed = SaveFile.Number(data, "seed", 0);
            // Si cambian las reglas del mundo se reparte de nuevo; el progreso se conserva.
            if (SaveFile.Number(data, "world", 0) != WorldVersion)
            {
                seed = 0;
                foreach (var key in new[] { "cars", "incar", "mycar", "props", "gone", "spent", VehicleUpgrades.Key }.Concat(data.Keys.Where(k => k.StartsWith("stash:")).ToList()))
                    data.Remove(key);
            }
            _forgotten.Seed = seed != 0 ? seed : System.Environment.TickCount | 1;
            _layout.Load(SaveFile.List(data, "gone"));
            Scenario.ScenicCars.Restore(SaveFile.List(data, "spent"));
            _blockades.Load(_forgotten.Seed);
            _dockPosts.Clear();
            _banditBlips.Clear();
            _noiseRadar.Clear();
            _sightRadar.Clear();
            _zombieBlips.Clear();
            _dockBlips.Clear();
            Diagnostics.StuckLog.Add(Game.Player.Character.Position, $"muelles: {Convoys.DockBlips.Purge()} iconos huérfanos de recargas anteriores borrados");
            Convoys.Convoy.HasDock = (route, side) => _docks.Pick(route, side) != null;
            _docks.Load(_forgotten.Seed);
            _population.Load(_forgotten.Seed);
            GameLoader.Load(data, _inventory, _needs, _community, _refuge, _nests);
            _dog.Load(data);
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
            _packGear.Restore(data.TryGetValue("pack", out var worn) ? worn : null, player);
            if (resume)
            {
                // En negro antes de mover al jugador, para que no se vea el salto.
                Screen.FadeOut(300);
                Script.Wait(350);
                _snapshot.Restore(player, data);
                if (afterDeath) Game.Player.Character.Health = Game.Player.Character.MaxHealth;
            }
            UltimoRefugio.Bag.Clothing.GarmentWear.Load(SaveFile.List(data, "ropa_estado"));
            UltimoRefugio.Bag.Clothing.GarmentWear.LoadStains(SaveFile.List(data, "ropa_sangre"));
            _closet.Load(SaveFile.List(data, "ropa"), SaveFile.List(data, "puesto"), Game.Player.Character);
            _cars.Load(SaveFile.List(data, "cars"), _snapshot.RideId);
            _moved.ForgetProps();
            _moved.LoadProps(SaveFile.List(data, "props"));
            // Una partida recién creada se guarda enseguida para no perder su reparto.
            _nextAutosave = Game.GameTime + (seed == 0 ? 15000 : AutosaveMs);
            // Se llena la zona con la pantalla en negro para que nada aparezca a la vista.
            _models.Preload();
            _loading.Begin();
            RestoreActors(data);
            _outposts.Mark();
            _refugees.Mark();
            _people.Mark();
            _talk.Restore(SaveFile.List(data, "favors"));
            _talk.RestoreHeard(SaveFile.List(data, "favors_heard"));
            _people.Restore(SaveFile.List(data, "people"));
            _outposts.Restore(SaveFile.List(data, "losses"));
            _fuel.Restore(SaveFile.List(data, "gas"));
            _refugees.Restore(SaveFile.List(data, "services"));
            _fuel.Mark();
            _scavenging.Restore(SaveFile.List(data, "looted"));
            _storage.Load(data);
            _personal.Load(data);
            _upgrades.Load(data);
            _worldWeapons.Restore(SaveFile.List(data, "drops"));
            _worldItems.Restore(SaveFile.List(data, "items"));
            Diagnostics.Discovery.Restore(SaveFile.List(data, "found"));
            _areaLoot.Restore(SaveFile.List(data, "cells"), SaveFile.List(data, "raros"));
            _bunkers.Restore(SaveFile.List(data, "bunkers"));
            _enterables.Restore(data);
            _interiorLootState.Restore(SaveFile.List(data, "interiores"));
            _containerStore.Load(data);
            _stories.Load(SaveFile.List(data, "unicos"));
            _supplies.Load(SaveFile.List(data, "suceso"));
            _bunkers.Mark();
            _scavenging.Mark();
            _nests.Mark();
            _strongholds.Restore(SaveFile.List(data, "bandos").ToList());
            _strongholds.Mark();
            _rescue.Restore(SaveFile.List(data, "socorro"));
            // Partida sin semilla (nueva o antigua): se apunta ya para que no cambie.
            if (seed == 0) Persist();
            _ready = true;
            TraceWorld("cargado");
            Diagnostics.StuckLog.Trace($"guardado: cargado resume={resume} objetos={SaveFile.List(data, "slots").Length} " +
                $"armas guardadas={SaveFile.List(data, "weapons").Length} en mano={PlayerSnapshot.Weapons(Game.Player.Character).Count}");
            UltimoRefugio.Ui.Notices.Info($"Último Refugio. {UltimoRefugio.Ui.InputGlyphs.Interact} actuar. Ayuda y controles: {UltimoRefugio.Config.Controls.Name(UltimoRefugio.Config.Controls.Menu)} o cruceta arriba.");
        }

        /// <summary>Un personaje propio se da por muerto antes de morir de verdad.</summary>
        // Siempre el cuerpo actual: tras cambiar de modelo, el anterior ya no existe y da 0 de vida.
        public bool Downed() => Wardrobe.IsCustom && !_creator.IsOpen && Game.Player.Character.Health <= Wardrobe.Floor;

        /// <summary>El creador ocupa la pantalla y los controles.</summary>
        public bool Creating => _creator.IsOpen;

        public void Customize()
        {
            // El cuerpo cambia: los compañeros se vuelven a unir al nuevo.
            _companions.Clear();
            _creator.Open(_look);
        }

        public Journal.JournalPanel Journal { get; }

        /// <summary>La conversación ocupa los controles.</summary>
        public bool Talking => _talk.IsOpen || _refugees.Trade.IsOpen || _refugees.Rest.Busy && !_refugees.Rest.Settling;

        /// <summary>Un panel que no es la mochila está abierto (botín, cadáver, maletero, contratar, mejoras, tienda, conversación, creador).</summary>
        public bool OtherPanelOpen => Creating || Talking || Loot.IsOpen || Corpse.IsOpen || Storage.IsOpen
            || _hireDialog.IsOpen || _rescue.DialogOpen || _mods.IsOpen || _madMenu.IsOpen || Journal.IsOpen;

        /// <summary>Cualquier panel abierto o pantalla de carga: la entrada es del panel, no del mundo.</summary>
        public bool ModalOpen => Bag.IsOpen || OtherPanelOpen || UiBlocked || _campaign.InScene;

        /// <summary>Durante la pantalla de carga del mod no se muestra ni se acciona ninguna interfaz.</summary>
        public bool UiBlocked => _loading.Loading;

        /// <summary>Lo abierto y lo que está en marcha, para el gestor de estados.</summary>
        public Actions.StateFlags Flags() => new Actions.StateFlags
        {
            Loading = UiBlocked, Creating = _creator?.IsOpen == true, Cinematic = _campaign?.InScene == true,
            Sleeping = _refugees?.Rest.Busy == true && !_refugees.Rest.Settling, Resting = _refugees?.Rest.Settling == true,
            Unjamming = _jam?.Working == true, Upgrading = _mods?.IsOpen == true || _madMenu?.IsOpen == true,
            Hiring = _hireDialog?.IsOpen == true || _rescue?.DialogOpen == true, Talking = _talk?.IsOpen == true, Trading = _refugees?.Trade.IsOpen == true,
            Looting = Loot?.IsOpen == true || Corpse?.IsOpen == true || Storage?.IsOpen == true, Inventory = Bag?.IsOpen == true,
            Journal = Journal?.IsOpen == true, Searching = _search?.Working == true,
            Repairing = _carWork?.Repair.Working == true, Armoring = _mods?.Working == true,
        };

        // Reparar, blindar y registrar: una sola a la vez y con la misma cancelación.
        private Actions.LongActions _work;

        private Actions.LongActions Work
        {
            get
            {
                if (_work != null || _search == null || _carWork == null || _mods == null) return _work;
                _work = new Actions.LongActions();
                _work.Add(_search);
                _work.Add(_carWork.Repair);
                _work.Add(_mods.Work);
                if (_jam != null) _work.Add(_jam);
                if (_refugees != null) _work.Add(_refugees.Rest);
                return _work;
            }
        }

        /// <summary>Cierra todos los paneles y cancela lo que esté en marcha, sin perder contenido.</summary>
        public void CloseUi()
        {
            if (Bag?.IsOpen == true) Bag.Toggle();
            if (Loot?.IsOpen == true) Loot.Close();
            if (Corpse?.IsOpen == true) Corpse.Close();
            if (Storage?.IsOpen == true) Storage.Close();
            Journal?.Close();
            _talk?.Close();
            _refugees?.Trade.Close();
            _refugees?.Rest.Abort();
            _hireDialog?.Close();
            _rescue?.CloseDialog();
            _mods?.Dismiss();
            if (_madMenu?.IsOpen == true) _madMenu.Close();
            Work?.AbortAll();
            UltimoRefugio.Ui.InputFocus.Reset();
        }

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
                _zones.Draw();
            }
            int camps = CampLights.Draw(player, _walls.Enclosures, LitPoints()) + SettlementLights.Draw(player, _blockades.Sites);
            int docks = _dockPosts.DrawLights();
            if (_ambientLighting != null)
                _ambientLighting.Frame(player, _forgotten.Seed, UltimoRefugio.Diagnostics.Switches.On("iluminacion_dinamica")
                    && !_loading.Loading && !Screen.IsFadedOut && !Screen.IsFadingOut && !UltimoRefugio.Ui.UiModal.Active);
            if (Game.GameTime >= _nextLightLog)
            {
                _nextLightLog = Game.GameTime + 60000;
                Diagnostics.StuckLog.Add(player.Position, $"luces: dibujadas={camps} muelles={docks} ambientales={_ambientLighting?.Drawn ?? 0}/{_ambientLighting?.Known ?? 0} hora={World.CurrentTimeOfDay.Hours} recintos={_walls.Enclosures.Count()} refugio={_refuge.Position.HasValue} campamentos de refugiados={_refugees.Centers.Count()}");
            }
            Convoys.StopCounter.Draw(player, _traffic.All);
            _freeze.Update(player, _loading.Loading, !Screen.IsFadedOut && !Screen.IsFadingIn, _horde.Members.Select(m => m.Ped));
            if (_loading.GroundReady && !_loading.Loading) _traffic.Frame();
            if (!_loading.Loading)
            {
                _runOver.Update(player, _horde.Members);
                _defenders.Update(player, _horde.Members.Select(m => m.Ped));
            }
            Headlights.Update(player, ToggleEngine, !UltimoRefugio.Ui.UiModal.Active);
            Engine.Update(player);
            Torch.Update(player, _inventory.Slots);
            if (_loading.Loading || Screen.IsFadedOut || Screen.IsFadingOut) return;
            // El objetivo en pantalla no se pinta encima del registro.
            if (!Journal.IsOpen) _campaign.Draw(player);
            if (_campaign.Covering) return;
            var ride = player.CurrentVehicle;
            // Sus imágenes se pintan siempre por encima de los paneles: con uno abierto no se dibuja.
            if (!UltimoRefugio.Ui.UiModal.Open)
                _hud.Draw(_fuel.Current(player), ride == null ? (float?)null : _damage.Life(ride), _alarm.Banner);
            if (HireOn) { _companions.TickLeaving(player); _hireDialog.Update(player); }
            _rescue.Frame(player);
            ShowPrompt(player);
            _enterables.Draw(player);
        }

        private int _nextLightLog;
        private Lighting.AmbientLighting _ambientLighting;
        private bool _decorSwitched;
        private readonly Infected.RunOver _runOver = new Infected.RunOver();
        private readonly Survivors.Defenders _defenders = new Survivors.Defenders();

        // Sitios con luz propia que no son un recinto con muros: el refugio del jugador y los campamentos de refugiados.
        private IEnumerable<Vector3> LitPoints() => _refuge.Position.HasValue ? _refugees.Centers.Concat(new[] { _refuge.Position.Value }) : _refugees.Centers;

        public void Update(Ped player)
        {
            Menus.FrameOverlay.Show(DrawFrame);
            _packGear.Update(player);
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
            if (UltimoRefugio.Diagnostics.Switches.On("blips")) _noiseRadar.Update(player.Position, _noise.Reach);
            // El minimapa dice la verdad: círculos con la vista y el ruido reales, y puntos solo dentro de lo que alcanzan.
            if (UltimoRefugio.Diagnostics.Switches.On("blips"))
            {
                _sightRadar.Update(player.Position, Senses.SightRange(player));
                _zombieBlips.Update(_horde.Members, player.Position);
            }
            _timer.Start();
            if (!_campaign.MusicBusy) _music.Update(SafeZones.Contains(player.Position), player.IsShooting || player.IsInCombat);
            _fuel.UpdateEveryFrame(player);
            _nests.Frame(player);
            if (_loading.GroundReady)
            {
                if (!_decorSwitched) { _decorSwitched = true; DecorSettings.ApplySwitches(); }
                if (UltimoRefugio.Diagnostics.Switches.On("decorado") && DecorMayRun()) _decor.Update(player);
                if (UltimoRefugio.Diagnostics.Switches.On("sombras")) UltimoRefugio.Decor.ShadowReach.Apply();
                CountReport(player);
                _perf.Sample();
                _timer.Mark("decorado");
                // Abrir cualquier panel cancela la tarea en marcha: nada avanza por detrás de un menú.
                if (Actions.StateTable.CancelsWork(UltimoRefugio.Ui.UiModal.State) && Work?.AbortAll() == true)
                    UltimoRefugio.Ui.Notices.Warn("Dejas lo que estabas haciendo.");
                _mods.Update(player);
                _madMenu.Update();
                if (!_loading.Loading && !ModalOpen) _carWork.UpdateEveryFrame(player);
                if (!ModalOpen) _search.Update(player);
                if (!ModalOpen) _jam.Update(player);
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
                if (!_loading.Loading && !player.IsDead) _relief.Update(player.Position.X, player.Position.Y, _campaign.SaveLine);
                _timer.Mark("poblacion");
                if (_loading.GroundReady && !_loading.Loading) _traffic.Drive();
                _timer.Mark("conducir camiones");
                // Con la pantalla aún en negro no gruñe nadie.
                UltimoRefugio.Diagnostics.Breadcrumb.Step("voces: inicio");
                if (!_loading.Loading && !Screen.IsFadedOut && !Screen.IsFadingIn) _voices.Update(_horde.Members, calm);
                UltimoRefugio.Diagnostics.Breadcrumb.Step("voces: fin");
            }
            bool warming = _loading.Loading;
            bool nearbyReady = _ruins.Settled && _barricades.PendingVehicles(player.Position) == 0;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("carga: inicio");
            bool loaded = _loading.Update(nearbyReady, _horde.Count, _population.LoadTarget);
            UltimoRefugio.Diagnostics.Breadcrumb.Step("carga: fin");
            if (loaded) _population.Loaded();
            if (loaded) TraceRespawn(player);
            if (loaded && _chooseLook)
            {
                _chooseLook = false;
                Customize();
                return;
            }
            UpdateCampaign(player);
            if (Game.GameTime < _nextSlow) return;
            _nextSlow = Game.GameTime + (warming ? FastIntervalMs : SlowIntervalMs);

            // No se autoguarda malherido: al morir se volvería a ese momento una y otra vez.
            // Lo que se lleva sí se guarda siempre, o al volver a entrar se pierde.
            if (Game.GameTime >= _nextAutosave && !_campaign.InScene && player.Health > Wardrobe.Floor + 50) SaveGame(player);
            else if (Game.GameTime >= _nextBelongings) SaveBelongings(player);
            UltimoRefugio.Diagnostics.Breadcrumb.Step("atmosfera");
            _atmosphere.Apply(SafeZones.Contains(player.Position), Indoors.Is(player), Torch.IsOn(player));
            _weather.Update();
            UltimoRefugio.Diagnostics.Breadcrumb.Step("puertas");
            Interiors.DoorUnlocker.Update(player);
            Interiors.InteriorOpener.Update(player);
            UltimoRefugio.Diagnostics.Breadcrumb.Step("noche");
            Night.Announce();
            UltimoRefugio.Diagnostics.Breadcrumb.Step("precarga de animaciones");
            _horde.Reaction.Preload();
            _timer.Start();
            UltimoRefugio.Diagnostics.Breadcrumb.Step("barrido: civilizacion");
            _civilization.Sweep(player);
            UltimoRefugio.Diagnostics.Breadcrumb.Step("barrido: tiendas");
            _shops.Sweep(player);
            UltimoRefugio.Diagnostics.Breadcrumb.Step("barrido: suelo");
            GroundKeeper.Sweep(player);
            UltimoRefugio.Diagnostics.Breadcrumb.Step("barrido: props");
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
                if (UltimoRefugio.Diagnostics.Switches.On("coches_escenario")) Scenario.ScenicCars.Update(player);
                if (UltimoRefugio.Diagnostics.Switches.On("bicis")) Scenario.AbandonedBikes.Update(player);
                if (UltimoRefugio.Diagnostics.Switches.On("coches_escenario")) Scenario.RoadScenes.Update(player);
                _layout.Update(player);
                _cars.Update(player);
                _moved.Update(player);
                _personal.Update();
                _franklinCar.Update(player);
                _upgradeService.Update();
                _madWorkshop.Update(player);
                _outposts.Update(player, _walls.Enclosures);
                _streamer.Preload(player.Position);
                _refugees.Update(player);
                _streamer.Level(player.Position, _refugees.People.Concat(_campGuards.People).Concat(_outposts.Members).Concat(_strongholds.People));
                _walls.Update(player, _refugees.Centers);
                _campGuards.Update(_walls.Camps, _factions.Survivors);
                _people.Update(player);
                _strongholds.Update(player);
                if (!player.IsDead) _encounters.PutBack(player);
                Saves.Roster.Fallen.Scan();
            }
            _timer.Mark("escenario y gente");
            var threats = SafeZones.Contains(player.Position)
                ? new List<Ped>() : _horde.Members.Select(m => m.Ped).ToList();
            _companions.Restore(player);
            _companions.Prune();
            if (!warming && UltimoRefugio.Diagnostics.Switches.On("perro"))
            {
                // En la campaña el perro no está hasta que lo encuentras, ni mientras actúa en una escena.
                if (_campaign.DogAvailable) _dog.Update(player);
                else _dog.Clear();
            }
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
            _fuel.Stations.SyncDebug(DebugMap.On);
            _density.Update((DebugMap.On || Diagnostics.Switches.On("mapa_densidad")) && !Zones.Roads.Pending);
            _zones.Update(DebugMap.On);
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
            if (UltimoRefugio.Diagnostics.Switches.On("defensa_refugio"))
                _meleeGuard.Update(_refugees.People.Concat(_strongholds.People), _people.Civilians,
                    _horde.Members.Select(m => m.Ped), _refugees.Centers, _factions.Survivors);
            _timer.Mark("civiles");
            _forgotten.Update(player.Position, _scavenging);
            _scavenging.Update(player);
            _supplies.Update(player);
            _searching.Update(player);
            _oneWeapon.Update(player);
            _worldWeapons.Update(player);
            _worldItems.Update(player);
            _damageGuard.Update(player);
            (_exposure ?? (_exposure = new Resources.Exposure(_needs))).Update(player);
            _deathDrops.Update(player);
            _areaLoot.Seed = _forgotten.Seed;
            _areaLoot.Update(player);
            _bunkers.Update(player);
            if (UltimoRefugio.Diagnostics.Switches.On("botin_interiores"))
            {
                _interiorWatch.Update(player);
                _interiorLoot.Update(player);
            }
            _enterables.Update(player);
            _refugeServices.Update(player);
            if (UltimoRefugio.Diagnostics.Switches.On("mapas_externos")) _externalMaps.Update(player);
            Diagnostics.Discovery.Update(player.Position);
            _timer.Mark("botin");
            _refuge.Update(player);
            _needs.Update(player);
            _nests.Update(player);
            _timer.Mark("nidos");
            if (!warming) _rescue.Update(player);
            _timer.Mark("radio y refugio");
            if (!warming) _encounters.Update(player, () => _horde.Members.Where(m => !m.IsGone).Select(m => m.Ped.Position).ToList());
            _timer.Mark("encuentros");
            Spawning.Leftovers.Update(player);
                        _spawner.Convert(player, Zones.Eased(Zones.Quota(player.Position), player.Position), _refuge.Position);
            _timer.Mark("peatones");
            _horde.Update(player, _outposts.Members.Concat(_companions.Peds).Concat(_traffic.Soldiers)
                .Concat(_encounters.People).Concat(_people.Peds).Concat(_strongholds.People).Concat(_campGuards.People).Concat(_refugees.People).Concat(_rescue.Peds).ToList(), _traffic.Gunners);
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
            UltimoRefugio.Ui.Notices.Status(Config.CampMaterials.ThroughBus ? "Entrada: autobús que se cruza" : "Entrada: paso entre dos autobuses", 5000);
        }

        public void NextNightLook()
        {
            if (_atmosphere.Look == null) return;
            UltimoRefugio.Ui.Notices.Status(_atmosphere.Look.Next(), 6000);
            _atmosphere.Preview();
        }

        /// <summary>Deja como nuevo el vehículo que se ocupa o el que se tiene al lado.</summary>
        public void RepairVehicle(Ped player)
        {
            var vehicle = player.CurrentVehicle ?? World.GetClosestVehicle(player.Position, 5f);
            if (vehicle == null || !vehicle.Exists())
            {
                UltimoRefugio.Ui.Notices.Status("No hay ningún vehículo que reparar.");
                return;
            }
            vehicle.IsPositionFrozen = false;
            vehicle.Repair();
            vehicle.EngineHealth = 1000f;
            _damage.Reset(vehicle);
            // Además del arreglo, el depósito se llena.
            _fuel.Set(vehicle, 100f);
            UltimoRefugio.Ui.Notices.Status("Vehículo reparado y con el depósito lleno.");
        }

        public void Interact(Ped player)
        {
            if (Talking || _mods.Busy || _madMenu.Busy) return;
            // Con una tarea en marcha, actuar solo la cancela.
            if (_search.Working) { _search.Cancel(player, "Dejas de buscar."); return; }
            if (Work?.AbortAll() == true) { UltimoRefugio.Ui.Notices.Warn("Dejas lo que estabas haciendo."); return; }
            if (_people.InReach(player) is var (person, ped))
            {
                _talk.Open(person, ped);
                return;
            }
            if (_rescue.Use(player)) return;
            var survivor = Candidate(player);
            if (HireOn && _companions.Nearest(player, UltimoRefugio.Config.HireCost.Reach) is var (hired, hiredPed)) _hireDialog.OpenManage(hired, hiredPed);
            else if (HireOn && survivor != null) _hireDialog.OpenHire(survivor);
            else if (survivor != null && _outposts.Take(survivor)) _companions.Recruit(player, survivor);
            else if (_traffic.Use(player, _refugees.Trade)) { }
            else if (_refugees.Use(player, v => { _damage.Reset(v); _fuel.Set(v, 100f); })) { }
            else if (_strongholds.Towns.Use(player)) { }
            else if (_chatter.Talk(player, Townsfolk, _campGuards.People.Concat(_strongholds.Towns.Escorts), _horde.Members.Select(m => m.Ped))) return;
            else if (_refugeServices.Use(player)) { }
            else if (_madWorkshop.Near(player)) OpenWorkshop();
            else if (_nests.ClaimsInteraction(player)) { }
            else if (_worldWeapons.PickUp(player, _oneWeapon)) { }
            else if (_worldItems.PickUp(_inventory, _pickup.Take)) { }
            else if (_scavenging.InReach(player)) _scavenging.Loot(player, Loot, _search, () => Garment(player, 25));
            else if (_searching.Search(player, Corpse, _search, () => Garment(player, 35))) { }
            else if (_enterables.Use(player)) { }
            else if (_entrances.Use(player)) { }
            else if (_supplies.Use(player, Storage, _search)) { }
            else if (_containers.Use(player, Storage, _search)) { }
            else if (_carWork.Use(player, Storage, _search)) { }
            else if (_fuel.Prompt(player) != null) _fuel.Refuel(player);
            else _carSleep.Use(player);
            Persist();
        }

        /// <summary>Gente de los campamentos con la que se puede charlar.</summary>
        private System.Collections.Generic.IEnumerable<Ped> Townsfolk => _refugees.People.Concat(_campGuards.People)
            .Concat(_strongholds.Towns.Townsfolk);

        private void Garment(Ped player, int percent)
        {
            if (_backpack.Free(player) > 0 && _closet.Find(player, percent) is string found)
                UltimoRefugio.Ui.Notices.Info($"También encuentras ropa: {found}.");
        }

        // Habla con el mecánico del taller Mad Max: mejoras de su coche (si lo tiene a mano) o directamente la tienda.
        private void OpenWorkshop()
        {
            var car = _personal.Live;
            if (car != null && car.Exists() && car.Position.DistanceTo(_madWorkshop.Center) < 60f) _mods.Open(car, true);
            else _madMenu.Open();
        }

        private void DeliverMadMax(Vehicle vehicle)
        {
            _personal.Claim(vehicle, true);
            _fuel.Set(vehicle, 100f);
            Persist();
        }

        private bool BuyMadMax()
        {
            var entry = _madMenu.Selected;
            if (entry == null || !_madShop.Buy(entry, _madWorkshop.Delivery, UltimoRefugio.Config.MadMaxSite.DeliveryHeading)) return false;
            CarPaid();
            return true;
        }

        // Tras cobrar con materiales del coche personal: marca sus baúles como cambiados y guarda.
        private void CarPaid()
        {
            var car = _personal.Live;
            if (car != null)
            {
                _storage.MarkModified(car, UltimoRefugio.Vehicles.VehicleZone.Trunk);
                _storage.MarkModified(car, UltimoRefugio.Vehicles.VehicleZone.Cabin);
            }
            Persist();
        }

        /// <summary>Hace del vehículo en el que va el jugador su vehículo personal.</summary>
        public void ClaimCar(Ped player)
        {
            _personal.Claim(player);
            Persist();
        }

        public void ReleaseCar()
        {
            _personal.Release();
            Persist();
        }

        public bool HasOwnCar => _personal.HasValid;

        public bool IsOwnCar(Vehicle vehicle) => _personal.IsMine(vehicle);

        /// <summary>Salida de emergencia de un sitio entrable (opción del menú).</summary>
        public void LeaveInterior(Ped player)
        {
            if (!_enterables.ForceExit(player)) UltimoRefugio.Ui.Notices.Status("No estás dentro de ningún sitio.");
        }

        /// <summary>Vehículo a menos de 3 m, a pie, que se puede hacer propio; nulo si no hay.</summary>
        /// <summary>Manda al perro al refugio asignado (o avisa de por qué no se puede).</summary>
        public void SendDogToRefuge(Ped player)
        {
            string why = _dog.WhyCannotSend(player);
            if (why != null) { UltimoRefugio.Ui.Notices.Info(why); return; }
            _dog.SendToRefuge();
            UltimoRefugio.Ui.Notices.Info("El perro corre al refugio. Lo encontrarás allí.");
            Persist();
        }

        public bool DogCallable(Ped player) => _campaign.DogAvailable && _dog.CanCall(player);

        public void CallDog() { _dog.Call(); Persist(); }

        public void DrawDogPrompt(Ped player, float progress, string keyLabel)
        {
            if (_campaign.DogAvailable) _dog.DrawRefuge(player, progress, keyLabel);
        }

        public void StartCampaign()
        {
            _campaign.Start();
            Persist();
        }

        public void SkipObjective() => _campaign.Skip();

        public Campaign.ResumeMark MissionMark => _campaign.Mark;

        private void UpdateCampaign(Ped player)
        {
            _campaign.Update(player, !_loading.Loading && !_chooseLook && !Screen.IsFadedOut);
            if (_campaign.InScene) CloseUi();
            _atmosphere.Cinema = _campaign.InScene;
            _atmosphere.CinemaLights = _campaign.InScene && (_campaign.Prologue || Indoors.Is(player));
            Config.SafeZones.Scene = _campaign.InScene ? player.Position : (GTA.Math.Vector3?)null;
            if (_campaign.TakeShot()) TraceShot(player);
            if (!_campaign.Dirty) return;
            // Dentro de una escena no se mira dónde está el jugador: se escribe solo el progreso.
            if (_campaign.InScene) Persist();
            else SaveGame(Game.Player.Character);
            _campaign.Saved();
        }

        private void TraceShot(Ped player) => Diagnostics.StuckLog.Trace(
            $"campaña: plano hora={World.CurrentTimeOfDay.Hours} interior={GTA.Native.Function.Call<int>(GTA.Native.Hash.GET_INTERIOR_FROM_ENTITY, player)} " +
            $"en pantalla={(player.IsOnScreen ? "sí" : "no")} Cinema={_atmosphere.Cinema} CinemaLights={_atmosphere.CinemaLights}");

        public Vehicle ClaimableVehicle(Ped player) => _claimTarget.Find(player);

        /// <summary>Hace propio el vehículo que el jugador tiene al lado.</summary>
        public void ClaimNearby(Vehicle vehicle)
        {
            _personal.Claim(vehicle);
            Persist();
        }

        // Maletero e interior del coche personal si está cargado y cerca; con ellos cuentan los materiales del refugio.
        private System.Collections.Generic.IEnumerable<UltimoRefugio.Items.SlotInventory> PersonalCarBoxes()
        {
            var car = _personal.Live;
            if (car == null || !car.Exists() || car.Position.DistanceTo(Game.Player.Character.Position) > UltimoRefugio.Config.RefugeCost.CarReach)
                yield break;
            foreach (var zone in new[] { UltimoRefugio.Vehicles.VehicleZone.Trunk, UltimoRefugio.Vehicles.VehicleZone.Cabin })
            {
                var box = _storage.Get(car, zone);
                if (box != null) yield return box;
            }
        }

        /// <summary>Dibuja el coste del refugio mientras se mantiene el botón de fijarlo o tras un intento fallido.</summary>
        public void DrawRefugeCost(bool holding)
        {
            var player = Game.Player.Character;
            if (player.IsInVehicle()) return;
            if (holding || _refugePanel.Active || PanelInZone && RefugeZoneWins(player)) _refugePanel.Draw(_refugeMaterials.Check());
        }

        // Con el interruptor panel_refugio_en_zona (por defecto activo) el coste se ve siempre dentro de la zona del refugio; a 0, como antes.
        private static bool PanelInZone => UltimoRefugio.Diagnostics.Switches.On("panel_refugio_en_zona");

        // En un punto donde se puede registrar o mover el refugio y con «refugio» como accionable ganador (o el árbitro apagado).
        private bool RefugeZoneWins(Ped player)
        {
            if (RefugePointHere(player) < 0 || _refuge.Contains(player.Position)) return false;
            var winner = UltimoRefugio.Ui.InteractionArbiter.Winner;
            return winner == null || winner == "refugio";
        }

        private readonly UltimoRefugio.Refuges.RefugePoints _refugePoints = new UltimoRefugio.Refuges.RefugePoints();

        // Con el interruptor refugio_en_puntos (por defecto activo) solo se registra un refugio en un punto marcado.
        private static bool PointsOnly => UltimoRefugio.Diagnostics.Switches.On("refugio_en_puntos");

        /// <summary>Dibuja los marcadores de puntos de refugio cercanos (solo a pie y con el interruptor activo).</summary>
        /// <param name="progress">Avance de mantener (0 a 1) para fijar el refugio.</param>
        public void DrawRefugePoints(Ped player, float progress = 0f)
        {
            if (!PointsOnly || player.IsInVehicle()) return;
            bool blocked = RefugePointHere(player) >= 0 && !_refuge.Contains(player.Position)
                && (!_refugeMaterials.CanPay() || _horde.CountNear(player.Position, SurvivalSettings.RefugeClearRadius) > 0);
            _refugePoints.Update(player.Position, progress, blocked, _refuge.Position);
        }

        /// <summary>Punto de refugio bajo los pies, solo si está dentro del radio exacto del marcador (-1 si no; -2 con el modo de puntos apagado).</summary>
        private int RefugePointExact(Ped player)
        {
            int point = RefugePointHere(player);
            return point >= 0 && !_refugePoints.Exact(point, player.Position) ? -1 : point;
        }

        /// <summary>Punto de refugio bajo los pies del jugador, o -1 (siempre -2 si el modo de puntos está apagado: cualquier sitio vale).</summary>
        private int RefugePointHere(Ped player) => player.IsInVehicle() ? -1 : !PointsOnly ? -2 : _refugePoints.Active(player.Position);

        /// <summary>Aviso flotante en el punto: registrar o mover el refugio (el coste lo dibuja el panel de requisitos).</summary>
        public string RefugePointPrompt(Ped player)
        {
            if (player.IsInVehicle()) return null;
            int point = RefugePointExact(player);
            if (point < 0 || _refuge.Contains(player.Position)) return null;
            return (_refuge.Position.HasValue ? "Mover refugio aquí" : "Registrar este refugio") + ": " + _refugePoints.NameOf(point);
        }

        public void PlaceRefuge(Ped player)
        {
            if (player.IsInVehicle()) return;
            int point = RefugePointExact(player);
            if (point == -1)
            {
                if (RefugePointHere(player) >= 0) UltimoRefugio.Ui.Notices.Info("Acércate al marcador para fijar el refugio.");
                return;
            }
            if (_horde.CountNear(player.Position, SurvivalSettings.RefugeClearRadius) > 0)
            {
                UltimoRefugio.Ui.Notices.Fail("Despeja la zona antes de fijar el refugio.");
                return;
            }
            if (_enterables.InsideNotRefuge)
            {
                UltimoRefugio.Ui.Notices.Fail("Este interior no sirve de refugio: busca una vivienda, garaje u oficina.");
                return;
            }
            if (!_refugeMaterials.CanPay())
            {
                _refugePanel.Flash();
                UltimoRefugio.Ui.Notices.Fail("Te faltan materiales para quedarte este refugio.");
                return;
            }
            _refugeMaterials.Pay();
            var car = _personal.Live;
            if (car != null)
            {
                _storage.MarkModified(car, UltimoRefugio.Vehicles.VehicleZone.Trunk);
                _storage.MarkModified(car, UltimoRefugio.Vehicles.VehicleZone.Cabin);
            }
            var spot = point >= 0 ? _refugePoints.Spot(point) : player.Position;
            _refuge.Place(spot, _refuge.Level);
            if (point >= 0) _refugePoints.Celebrate(spot);
            _enterables.ClaimIfInside();
            Persist();
            UltimoRefugio.Ui.Notices.Good("Refugio establecido.");
        }

        /// <summary>Lo que haría mantener la cruceta aquí («para fijar el refugio»), o nulo si no vale (infectados cerca, refugio completo).</summary>
        public string RefugeHoldText(Ped player) =>
            player.IsInVehicle() ? null
            : RefugePointExact(player) == -1 && !_refuge.Contains(player.Position) ? null
            : _refuge.Contains(player.Position) ? (_refuge.CanUpgrade ? "para mejorar el refugio" : null)
            : _horde.CountNear(player.Position, SurvivalSettings.RefugeClearRadius) == 0 ? "para fijar el refugio" : null;

        public void UpgradeRefuge(Ped player)
        {
            if (player.IsInVehicle()) return;
            UltimoRefugio.Ui.Notices.Info(_refuge.Contains(player.Position) ? _refuge.Upgrade() : "Solo se mejora desde el refugio.");
            Persist();
        }

        /// <summary>Con mando: dentro del refugio lo mejora; fuera, lo fija ahí.</summary>
        public void HoldRefuge(Ped player)
        {
            if (player.IsInVehicle()) return;
            if (_refuge.Contains(player.Position)) UpgradeRefuge(player);
            else PlaceRefuge(player);
        }

        /// <summary>Con teclado, mostrar el aviso y el coste al estar en un punto; con mando lo cubre el aviso de mantener.</summary>
        public void DrawKeyboardRefugePrompt(Ped player)
        {
            if (player.IsInVehicle()) return;
            string text = RefugePointPrompt(player);
            if (text == null) return;
            // Un solo accionable a la vez: el punto de refugio cede ante cualquier otro.
            if (!UltimoRefugio.Ui.InteractionArbiter.Claim("refugio", UltimoRefugio.Ui.InteractionArbiter.RefugePoint, 0f)) return;
            UltimoRefugio.Ui.WorldPrompt.Show(text, player.Position + new Vector3(0f, 0f, 1.9f), null, UltimoRefugio.Config.Controls.PlaceRefuge.ToString());
            if (!PanelInZone) _refugePanel.Draw(_refugeMaterials.Check());
        }

        public void SaveGame(Ped player, bool announce = false)
        {
            _nextAutosave = Game.GameTime + AutosaveMs;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("guardar: estado del jugador");
            SyncWorld(player);
            _snapshot.Capture(player);
            TraceWorld("guardado");
            UltimoRefugio.Diagnostics.Breadcrumb.Step("guardar: partida");
            Persist();
            UltimoRefugio.Diagnostics.Breadcrumb.Step("guardar: poblacion");
            _population.Save();
            UltimoRefugio.Diagnostics.Breadcrumb.Step("guardar: fin");
            if (announce) UltimoRefugio.Ui.SaveIndicator.Show();
        }

        private void SyncWorld(Ped player)
        {
            _cars.Sync(player);
            _moved.Sync();
            Scenario.ScenicCars.Reconcile();
            CaptureActors();
        }

        private void TraceWorld(string when) => Diagnostics.StuckLog.Trace($"mundo {when}: coches={_cars.Count} objetos={_moved.PropCount} "
            + $"suelo={_worldItems.Count} armas={_worldWeapons.Count} decorado_retirado={_layout.GoneCount} plazas_gastadas={Scenario.ScenicCars.SpentCount} "
            + ActorCounts());

        // Mochila y armas, sin mover el punto al que se vuelve.
        private void SaveBelongings(Ped player)
        {
            _nextBelongings = Game.GameTime + BelongingsMs;
            // Con el cuerpo de la historia puesto por el juego no hay armas nuestras que apuntar.
            if (!_ready || _loading.Loading || _campaign.InScene || player.IsDead || _look.Custom && !Wardrobe.IsCustom) return;
            _snapshot.CaptureWeapons(player);
            Persist();
        }

        /// <param name="player">El jugador si sigue libre y vivo; nulo conserva la última posición.</param>
        /// <param name="aborted">Recarga del mod: ya no se puede esperar.</param>
        public void Stop(Ped player, bool undress = true, bool aborted = false)
        {
            // Lo que quede en una caja o un cadáver abiertos se devuelve antes de guardar.
            if (_ready) CloseUi();
            // Antes de capturar: si no, se guardaría el sitio del creador.
            _creator.Close(aborted);
            // Recargado a media carga: escribir ahora borraría lo que aún no se ha leído.
            if (!_ready) { Discard(undress); return; }
            if (player != null)
            {
                SyncWorld(player);
                _snapshot.Capture(player);
                TraceWorld("guardado");
            }
            Persist();
            Discard(undress);
        }

        // Con el interruptor carga_escalonada el decorado espera 6 s tras acabar la pantalla de carga.
        private bool DecorMayRun() => !UltimoRefugio.Diagnostics.Switches.Opt("carga_escalonada") || _loading.Loading == false && (_loading.EndedAt == 0 || Game.GameTime - _loading.EndedAt > 6000);

        private int _countFrame;

        // Cada 30 fotogramas deja un recuento en el rastro de pasos.
        private void CountReport(Ped player)
        {
            if (Game.FrameCount - _countFrame < 30) return;
            _countFrame = Game.FrameCount;
            int peds = World.GetAllPeds().Length, vehicles = World.GetAllVehicles().Length;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("recuento: decor=" + _decor.Live + " prados=" + _decor.LiveBy('m') + " arboles=" + _decor.LiveBy('t')
                + " lejos=" + _decor.FarLive + " mapas=" + _externalMaps.Alive + " ped=" + peds + " veh=" + vehicles
                + " obj=" + UltimoRefugio.Spawning.PropBudget.Count);
        }

        /// <summary>Retira todo del mundo sin escribir la partida.</summary>
        /// <param name="died">Descarte tras morir: los zombis vuelven al reparto inicial de la semilla.</param>
        public void Discard(bool undress = true, bool died = false)
        {
            // Descartar también ocurre tras un fallo: cerrar paneles no puede impedir el resto de la limpieza.
            try { CloseUi(); }
            catch (System.Exception error) when (!(error is System.Threading.ThreadAbortException))
            {
                Diagnostics.Breadcrumb.Step("cerrar interfaz: " + error.Message);
            }
            _campaign.Clear();
            Config.SafeZones.Scene = null;
            _refugePoints.ClearBlips();
            Convoys.Loosen.RestoreAll();
            Menus.FrameOverlay.Hide();
            _loading.Cancel();
            _creator.Close();
            // La invulnerabilidad temporal (carga, menús, gracia tras morir) no sobrevive al mod.
            _freeze.Cancel(Game.Player.Character);
            Game.Player.Character.IsInvincible = false;
            // Las misiones y la recarga necesitan el personaje de la historia.
            if (undress) _wardrobe.Undress();
            _models.Release();
            _music.Dispose();
            _mixer.Dispose();
            // Tras morir el censo no se escribe: llevaría el cúmulo que acudió al lugar de la muerte.
            if (died) ForgetZombies();
            else _population.Save();
            _traffic.Clear();
            DebugMap.Clear();
            _density.Clear();
            _zones.Clear();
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
            _dog.Clear();
            _barricades.Clear();
            _gates.Clear();
            _ruins.Clear();
            _jams.Clear();
            Scenario.ScenicCars.Clear();
            Scenario.AbandonedBikes.Clear();
            Scenario.RoadScenes.Clear();
            // Al recargar en caliente, los iconos y el decorado de muelles de esta instancia no pueden quedar huérfanos.
            _dockPosts.Clear();
            _dockBlips.Clear();
            _banditBlips.Clear();
            _noiseRadar.Clear();
            _sightRadar.Clear();
            _zombieBlips.Clear();
            _layout.Clear();
            _decor.Clear();
            _cars.Clear();
            _moved.Clear();
            _personal.Clear();
            _madWorkshop.Clear();
            _scavenging.Clear();
            _supplies.Clear();
            _worldWeapons.Clear();
            _worldItems.Clear();
            _interiorLoot.Clear();
            _interiorLootState.Clear();
            _containerStore.Clear();
            _supplies.Clear();
            _stories.Clear();
            UltimoRefugio.Bag.Clothing.GarmentWear.Clear();
            UltimoRefugio.Weapons.WeaponWear.Clear();
            _bunkers.Clear();
            _enterables.Clear();
            _refugeServices.Clear();
            _externalMaps.Clear();
            _packGear.Clear();
            Diagnostics.Discovery.Clear();
            _refuge.Clear();
            _nests.Clear();
            _campGuards.Clear();
            _strongholds.Clear();
            _rescue.Clear();
            _encounters.Clear();
            // Después de todo lo que suelta personajes.
            Spawning.Leftovers.Clear();
            _fuel.Clear();
            _civilization.Restore();
            _atmosphere.Restore();
            _weather.Restore();
        }

        private const float ZombieTraceRadius = 60f;
        private GTA.Math.Vector3? _diedAt;

        // Se llama antes de vaciar la horda y la custodia de cadáveres.
        private void ForgetZombies()
        {
            var at = Game.Player.Character.Position;
            int alive = _horde.Members.Count(m => m.Ped.Exists());
            Diagnostics.StuckLog.Trace($"muerte: se borran {alive} infectados de la horda y {Spawning.Leftovers.Count} cadáveres/sobrantes; "
                + $"{_horde.CountNear(at, ZombieTraceRadius)} infectados a menos de {ZombieTraceRadius:0} m del punto de muerte; censo al reparto inicial");
            _population.Forget();
            _relief.Record(at.X, at.Y);
        }

        // Ya repoblado: cuántos quedan junto a donde murió y junto a donde reaparece.
        private void TraceRespawn(Ped player)
        {
            if (!_diedAt.HasValue) return;
            Diagnostics.StuckLog.Trace($"reaparición: {_horde.CountNear(_diedAt.Value, ZombieTraceRadius)} infectados a menos de {ZombieTraceRadius:0} m del punto de muerte, "
                + $"{_horde.CountNear(player.Position, ZombieTraceRadius)} de la reaparición");
            _diedAt = null;
        }

        // Con el interruptor contratar_materiales (por defecto activo) contratar cuesta materiales y se puede despedir; a 0, como antes.
        private static bool HireOn => UltimoRefugio.Diagnostics.Switches.On("contratar_materiales");

        /// <summary>Alta pagada: saca al defensor de su puesto, cobra (mochila, luego coche) y lo une. Falso si no pudo.</summary>
        private bool HireSurvivor(Ped survivor)
        {
            var cost = UltimoRefugio.Config.HireCost.Companion;
            if (!_ledger.CanPay(cost) || !_outposts.Take(survivor)) return false;
            _ledger.Pay(cost);
            MarkCarModified();
            _companions.Recruit(Game.Player.Character, survivor);
            Persist();
            return true;
        }

        /// <summary>Despido: sale del grupo y de la partida guardada, se va andando y no se vuelve a contratar al instante.</summary>
        private void DismissMember(Member member)
        {
            _companions.Dismiss(Game.Player.Character, member);
            RefundHire();
            _hireDialog.StartCooldown();
            Persist();
            UltimoRefugio.Ui.Notices.Info($"{member.Name} ha sido despedido.");
        }

        private void RefundHire()
        {
            int percent = UltimoRefugio.Config.HireCost.RefundPercent;
            if (percent <= 0) return;
            foreach (var (id, count) in UltimoRefugio.Config.HireCost.Companion)
            {
                var def = UltimoRefugio.Items.ItemCatalog.Get(id);
                int back = count * percent / 100;
                if (def != null && back > 0) _inventory.Slots.TryAdd(new UltimoRefugio.Items.ItemStack(def, back));
            }
        }

        private void MarkCarModified()
        {
            var car = _personal.Live;
            if (car == null) return;
            _storage.MarkModified(car, UltimoRefugio.Vehicles.VehicleZone.Trunk);
            _storage.MarkModified(car, UltimoRefugio.Vehicles.VehicleZone.Cabin);
        }

        private Ped Candidate(Ped player) => _companions.IsFull || _alarm.Active ? null
            : _outposts.Members.FirstOrDefault(p => p.Exists() && !p.IsDead
                && p.Position.DistanceTo(player.Position) < SurvivalSettings.InteractRadius);

        private void Persist() =>
            _save.Write(_inventory, _needs, _community, _refuge.Position, _refuge.Level, _nests.Burned, _snapshot.Lines.Concat(new[] { _nests.SaveLine, _scavenging.SaveLine, _rescue.SaveLine, _worldWeapons.SaveLine, _worldItems.SaveLine, _interiorLootState.SaveLine, _packGear.SaveLine, _areaLoot.SaveLine, _areaLoot.RareLine, _stories.SaveLine, _supplies.SaveLine, _bunkers.SaveLine, Diagnostics.Discovery.SaveLine, _talk.SaveLine, _cars.SaveLine, _cars.CurrentLine, _moved.PropsLine, _closet.SaveLine, _closet.WornLine, UltimoRefugio.Bag.Clothing.GarmentWear.SaveLine, UltimoRefugio.Bag.Clothing.GarmentWear.StainLine, _strongholds.SaveLine, "seed=" + _forgotten.Seed, "world=" + WorldVersion,
                _people.SaveLine, _outposts.SaveLine, _fuel.SaveLine, _refugees.SaveLine, _personal.SaveLine, _upgrades.SaveLine, _dog.SaveLine, _campaign.SaveLine, _talk.HeardLine, _layout.SaveLine, Scenario.ScenicCars.SaveLine })
                .Concat(_campaign.StepLines)
                .Concat(_storage.SaveLines)
                .Concat(_containerStore.SaveLines)
                .Concat(_enterables.SaveLines)
                .Concat(_actorLines)
                .Concat(_chooseLook ? new string[0] : new[] { "look=" + _look.Serialize() }));

        private void ShowPrompt(Ped player)
        {
            string fuel;
            if (UltimoRefugio.Ui.UiModal.Active || Talking || _search.Working) return;
            // Los avisos flotan sobre aquello a lo que se refieren; sin sitio concreto, sobre la cabeza del jugador.
            var head = player.Position + new GTA.Math.Vector3(0f, 0f, 1.3f);
            // Todo lo de esta cadena es un solo candidato («interactuar»): la prioridad la fija la rama que casa.
            void Say(string text, int prio, GTA.Math.Vector3? at = null)
            {
                float distance = at.HasValue ? at.Value.DistanceTo(player.Position) : 0f;
                if (UltimoRefugio.Ui.InteractionArbiter.Claim(InteractId, prio, distance)) UltimoRefugio.Ui.WorldPrompt.Show(text, at ?? head);
            }
            const int svc = UltimoRefugio.Ui.InteractionArbiter.Service, loot = UltimoRefugio.Ui.InteractionArbiter.Loot, door = UltimoRefugio.Ui.InteractionArbiter.Door, veh = UltimoRefugio.Ui.InteractionArbiter.Vehicle;
            if (_people.InReach(player) is var (person, npc)) Say($"Pulsa ~INPUT_CONTEXT~ para hablar con {person.Name}", svc, npc.Position + new GTA.Math.Vector3(0f, 0f, 1.1f));
            else if (_rescue.Prompt(player) is var (helpText, helpAt) && helpText != null) Say(helpText, svc, helpAt);
            else if (HireOn && _companions.Nearest(player, UltimoRefugio.Config.HireCost.Reach) is var (mate, matePed)) Say($"Pulsa ~INPUT_CONTEXT~ para hablar con {mate.Name}", svc, matePed.Position + new GTA.Math.Vector3(0f, 0f, 1.1f));
            else if (Candidate(player) is Ped recruit) Say(HireOn ? "Pulsa ~INPUT_CONTEXT~ para contratar" : "Pulsa ~INPUT_CONTEXT~ para reclutar", svc, recruit.Position + new GTA.Math.Vector3(0f, 0f, 1.1f));
            else if (_refugees.Prompt(player) is string service) Say(service, svc);
            else if (_strongholds.Towns.Prompt(player) is string town) Say(town, svc);
            else if (_chatter.CanTalk(player, Townsfolk)) Say("Pulsa ~INPUT_CONTEXT~ para hablar", svc);
            else if (_refugeServices.Prompt(player) is string aid) Say(aid, svc);
            else if (_madWorkshop.Prompt(player) is string shop) Say(shop, svc, _madWorkshop.Center + new GTA.Math.Vector3(0f, 0f, 1.1f));
            else if (_worldWeapons.Prompt is string weapon) Say(weapon, loot);
            else if (_worldItems.Prompt is string thing) Say(thing, loot, _worldItems.PromptAt);
            else if (_scavenging.InReach(player)) Say("Pulsa ~INPUT_CONTEXT~ para saquear", loot, _scavenging.PromptAt(player));
            else if (_searching.Prompt != null) Say(_searching.Prompt, loot, _searching.PromptAt);
            else if (_enterables.Prompt(player) is { } entry) Say(entry.Text, door, entry.At);
            else if (_entrances.Prompt(player) is string gate) Say(gate, door);
            else if (_supplies.Prompt(player) is var (supplyText, supplyAt) && supplyText != null) Say(supplyText, loot, supplyAt);
            else if (_containers.Prompt(player) is var (boxText, boxAt) && boxText != null) Say(boxText, loot, boxAt);
            else if (_carWork.Prompt(player) is var (carText, carAt) && carText != null) Say(carText, veh + 10, carAt);
            else if ((fuel = _fuel.Prompt(player)) != null) Say(fuel, loot);
            else if (_carSleep.Prompt(player) is string nap) Say(nap, UltimoRefugio.Ui.InteractionArbiter.Nap);
        }

        /// <summary>Id del candidato único de «actuar» en el árbitro de accionables.</summary>
        internal const string InteractId = "interactuar";
    }
}
