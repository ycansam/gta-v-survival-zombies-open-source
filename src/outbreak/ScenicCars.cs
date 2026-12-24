using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Memory;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Scenario
{
    /// <summary>
    /// Coches de escenario: sustituyen a las carcasas estáticas (prop_rub_carwreck_*, buswreck, trukwreck) por vehículos
    /// reales y dinámicos. Los sistemas solo apuntan sitios (<see cref="Offer(Vector3, float, string, object)"/>); aquí se crean
    /// a menos de 150 m, se descargan a más de 190 m y hay un tope propio. Sin hueco en la reserva de vehículos no se crea nada.
    /// </summary>
    internal static class ScenicCars
    {
        public const float Reach = 450f;
        private const float Load = 150f, Unload = 190f, GridCell = 1.5f, GroundWait = 100f;
        private const int MaxLive = 60, MaxEntries = 1400, MaxTries = 5, TickMs = 400, MaxSpent = 3000, MaxProbes = 6, WaitMs = 1200;

        private sealed class Entry
        {
            public long Key;
            public Vector3 At;
            public float Heading;
            public int Kind, Seed, Tries, Preferred, Next;
            public object Tag;
            public Vehicle Live;
        }

        // Cada hash de carcasa y su clase: 0 turismo, 1 autobús, 2 camión.
        private static readonly Dictionary<int, int> Shells = BuildShells();
        private static readonly Dictionary<long, Entry> Entries = new Dictionary<long, Entry>();
        // Sitios cuyo coche se llevó el jugador (ya lo recuerda ParkedCars): no se vuelve a crear en el original.
        private static readonly HashSet<long> Spent = new HashSet<long>();
        private static int _next;

        private static readonly string[] Cars =
        {
            "emperor2", "asterope", "premier", "ingot", "sentinel", "blista", "futo", "regina", "stratum", "intruder",
            "fugitive", "primo", "asea", "minivan", "sadler", "bison", "rebel", "tailgater", "washington", "dilettante",
        };
        private static readonly string[] Vans =
        {
            "burrito", "burrito2", "burrito3", "speedo", "speedo2", "rumpo", "rumpo2", "minivan", "minivan2", "bison", "bison2", "bison3", "gburrito", "gburrito2",
            "youga", "youga2", "surfer", "surfer2", "paradise", "pony", "pony2", "camper", "taco", "journey", "boxville", "boxville2", "boxville3", "bobcatxl", "sadler",
        };
        private static readonly string[] Trucks =
        {
            "mule", "mule2", "mule3", "benson", "pounder", "packer", "phantom", "hauler", "biff", "flatbed", "tiptruck", "tiptruck2", "mixer", "mixer2", "rubble",
            "stockade", "towtruck", "towtruck2", "utillitruck", "utillitruck3", "scrap", "trash", "trash2",
        };
        // Variedad de entorno: cada clase tiene su probabilidad en PickCar; los nombres que no existan en esta versión se descartan al elegir.
        private static readonly string[] Luxury =
        {
            "stretch", "superd", "cognoscenti", "cog55", "windsor", "windsor2", "schafter3", "schafter4", "schafter5", "schafter6", "oracle2", "jackal", "exemplar", "f620",
            "zion", "zion2", "felon", "felon2", "sentinel2", "baller", "baller2", "baller3", "huntley", "cavalcade", "cavalcade2", "patriot", "patriot2", "xls", "toros", "rolsa",
        };
        private static readonly string[] Supers =
        {
            "adder", "zentorno", "entityxf", "turismor", "infernus", "vacca", "bullet", "cheetah", "osiris", "t20", "reaper", "fmj", "pfister811", "tempesta", "visione",
            "autarch", "italigtb", "nero", "penetrator", "sc1", "tyrus", "gp1", "le7b", "tezeract", "vagner", "xa21", "cyclone", "voltic", "banshee", "carbonizzare",
            "comet2", "comet3", "coquette", "feltzer2", "furoregt", "jester", "jester2", "khamelion", "lynx", "massacro", "ninef", "ninef2", "pariah", "rapidgt", "rapidgt2",
            "schwarzer", "seven70", "specter", "streiter", "sultan", "surano", "verlierer2", "elegy", "elegy2", "revolter", "raiden", "neon", "flashgt", "gb200", "hotring",
            "ruston", "savestra", "stromberg", "thrax", "zorrusso", "deveste", "emerus", "krieger", "locust", "s80", "neo", "paragon", "jugular", "komoda", "imorgon",
        };
        private static readonly string[] Muscle =
        {
            "dominator", "dominator2", "gauntlet", "gauntlet2", "sabregt", "sabregt2", "ruiner", "buccaneer", "buccaneer2", "tampa", "vigero", "stalion", "dukes", "phoenix",
            "picador", "blade", "chino", "chino2", "faction", "faction2", "moonbeam", "nightshade", "slamvan", "virgo", "voodoo", "voodoo2", "hotknife", "hermes", "hustler",
            "tornado", "tornado2", "peyote", "btype", "btype2", "btype3", "casco", "coquette2", "coquette3", "fagaloa", "gt500", "jb700", "mamba", "manana", "monroe",
            "pigalle", "rapidgt3", "stinger", "stingergt", "torero", "turismo2", "viseris", "z190", "ardent", "tulip", "yosemite",
        };
        private static readonly string[] Suvs =
        {
            "bjxl", "dubsta", "dubsta2", "fq2", "granger", "gresley", "landstalker", "mesa", "mesa3", "rancherxl", "rebel2", "sandking", "sandking2", "seminole", "kamacho",
            "guardian", "bifta", "blazer", "brawler", "dune", "bodhi2", "dloader", "caracara", "everon", "hellion", "outlaw",
        };
        private static readonly string[] Compacts =
        {
            "asbo", "blista2", "brioso", "club", "dilettante", "issi2", "issi3", "panto", "prairie", "rhapsody", "weevil", "kanjo",
        };
        // Servicios y vehículos oficiales abandonados.
        private static readonly string[] Service =
        {
            "taxi", "police", "police2", "police3", "policeold1", "policeold2", "sheriff", "sheriff2", "ambulance", "firetruk", "fbi", "fbi2", "pranger", "lguard",
            "pbus", "coach", "tourbus", "rentalbus", "airbus", "trash",
        };
        // Motos abandonadas (clase 3): salen rotas. Los que no existan en esta versión del juego se descartan al elegir.
        private static readonly string[] Bikes =
        {
            "sanchez", "bati", "faggio", "bagger", "daemon", "double", "nemesis", "hexer", "ruffian", "pcj", "vader", "akuma", "esskey", "carbonrs", "chimera",
            "cliffhanger", "diablous", "enduro", "fcr", "gargoyle", "hakuchou", "innovation", "lectro", "manchez", "nightblade", "ratbike", "sovereign", "thrust",
            "vindicator", "wolfsbane", "zombiea", "zombieb", "bf400", "defiler", "avarus", "vortex", "stryder", "sanctus",
        };
        // Monster trucks: muy poca probabilidad entre los sitios de turismo; salen sanos.
        private static readonly string[] Monsters =
        {
            "monster", "monster3", "monster4", "monster5", "bruiser", "bruiser2", "bruiser3", "marshall", "rcbandito",
        };
        private static readonly HashSet<int> MonsterHashes = new HashSet<int>(Monsters.Select(Game.GenerateHash));

        /// <summary>Clase de sitio: moto abandonada.</summary>
        public const int BikeKind = 3;
        /// <summary>Probabilidad (0 a 1) de que un sitio de turismo sea un monster truck.</summary>
        public const double MonsterChance = 0.0075;
        /// <summary>Porcentaje de motos que aparecen caídas de lado.</summary>
        public const int FallenBikePercent = 30;
        // Colores de pintura apagados u oscuros (índices del juego).
        private static readonly int[] Paints = { 0, 1, 4, 5, 12, 27, 64, 88, 111 };

        /// <summary>Zonas donde ahora no se puede aparecer; la rellena quien la conoce.</summary>
        public static Func<Vector3, bool> Avoid { get; set; }

        /// <summary>El jugador se ha llevado o movido el coche de una pieza: quien la guardó debe olvidarla.</summary>
        public static event Action<object> Taken;

        public static string SaveLine => "spent=" + string.Join(",", Spent);
        public static int SpentCount => Spent.Count;

        /// <summary>Sitios cuyo coche ya se había llevado el jugador en la partida que se carga.</summary>
        public static void Restore(IEnumerable<string> keys)
        {
            Spent.Clear();
            foreach (var key in keys)
                if (long.TryParse(key, out long value)) Spent.Add(value);
        }

        public static bool IsSpent(Vector3 at) => Spent.Contains(KeyOf(at));

        public static void Spend(Vector3 at)
        {
            if (Spent.Count < MaxSpent) Spent.Add(KeyOf(at));
        }

        /// <summary>Antes de guardar: suelta ya los que el jugador se ha llevado.</summary>
        public static void Reconcile()
        {
            var ride = Game.Player.Character.CurrentVehicle;
            foreach (var entry in Entries.Values.Where(e => e.Live != null && e.Live.Exists() && (e.Live == ride || MovedThings.Is(e.Live))).ToList())
                Release(entry);
        }

        public static int Live => Entries.Values.Count(e => e.Live != null);
        /// <summary>Sitios que esperan a que se aparte el jugador o se despeje el punto.</summary>
        public static int Waiting => Entries.Values.Count(e => e.Live == null && e.Next > Game.GameTime && e.At.DistanceTo2D(Game.Player.Character.Position) < Load);
        /// <summary>Sitios apuntados (con o sin coche vivo).</summary>
        public static int Pending => Entries.Count;
        /// <summary>Veces que el juego rechazó crear un coche (acumulado).</summary>
        public static int Rejected { get; private set; }

        public static bool IsShell(string name) => name != null && Shells.ContainsKey(Game.GenerateHash(name));

        public static bool IsShell(int hash) => Shells.ContainsKey(hash);

        public static void Offer(Vector3 at, float heading, string shellName, object tag = null) =>
            Offer(at, heading, Game.GenerateHash(shellName), tag);

        /// <summary>Apunta un sitio con coche (idempotente: el mismo punto no se duplica).</summary>
        public static void Offer(Vector3 at, float heading, int shellHash, object tag = null)
        {
            if (!Shells.TryGetValue(shellHash, out int kind)) return;
            long key = KeyOf(at);
            if (Entries.ContainsKey(key) || Spent.Contains(key)) return;
            if (Entries.Count >= MaxEntries) Prune();
            if (Entries.Count >= MaxEntries) return;
            Entries[key] = new Entry
            {
                Key = key, At = at, Heading = heading, Kind = kind, Tag = tag,
                Seed = (int)(key ^ (key >> 32)) * 31 + shellHash,
            };
        }

        /// <summary>Apunta un sitio con un coche de la clase dada (0 turismo, 1 autobús, 2 camión); el modelo preferido se usa si existe y es un coche.</summary>
        public static void OfferCar(Vector3 at, float heading, int kind, int preferredModel, object tag)
        {
            long key = KeyOf(at);
            if (kind == BikeKind && !KeepsBike(key)) return;
            if (Entries.ContainsKey(key) || Spent.Contains(key)) return;
            if (Entries.Count >= MaxEntries) Prune();
            if (Entries.Count >= MaxEntries) return;
            Entries[key] = new Entry
            {
                Key = key, At = at, Heading = heading, Kind = kind, Tag = tag, Preferred = preferredModel,
                Seed = (int)(key ^ (key >> 32)) * 31 + kind,
            };
        }

        // Solo la mitad de los sitios de moto llevan moto; el mismo sitio decide siempre igual, también al recargar.
        private static bool KeepsBike(long key) => unchecked((ulong)key * 0x9E3779B97F4A7C15UL) >> 63 == 0;

        public static void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            BikeSettle.Update();
            _next = Game.GameTime + TickMs;
            var ride = player.CurrentVehicle;
            int live = 0;
            foreach (var entry in Entries.Values.ToList())
            {
                float distance = entry.At.DistanceTo2D(player.Position);
                if (entry.Live != null)
                {
                    if (!entry.Live.Exists()) { entry.Live = null; Entries.Remove(entry.Key); continue; }
                    // Destrozado de lejos: se recuerda como quedó.
                    if (entry.Live.IsDead) MovedThings.Keep(entry.Live);
                    // Lo que el jugador conduce o empuja pasa a ParkedCars y deja de ser de escenario.
                    if (entry.Live == ride || MovedThings.Is(entry.Live)) { Release(entry); continue; }
                    if (distance > Unload) { entry.Live.Delete(); entry.Live = null; }
                    else live++;
                }
                else if (distance > Reach) Entries.Remove(entry.Key);
            }
            Create(player, live);
        }

        /// <summary>Cede un hueco de la reserva descartando el coche de escenario más lejano; falso si no hay ninguno.</summary>
        public static bool Shed(Vector3 from)
        {
            var far = Entries.Values.Where(e => e.Live != null && e.Live.Exists() && !MovedThings.Is(e.Live) && e.Live != Game.Player.Character.CurrentVehicle)
                .OrderByDescending(e => e.Live.Position.DistanceTo2D(from)).FirstOrDefault();
            if (far == null) return false;
            far.Live.Delete();
            far.Live = null;
            return true;
        }

        public static void Clear()
        {
            var ride = Game.Player.Character.CurrentVehicle;
            foreach (var entry in Entries.Values)
                if (entry.Live != null && entry.Live.Exists() && entry.Live != ride && !MovedThings.Is(entry.Live)) entry.Live.Delete();
            Entries.Clear();
            Spent.Clear();
            BikeSettle.Clear();
        }

        private static void Release(Entry entry)
        {
            Entries.Remove(entry.Key);
            if (Spent.Count < MaxSpent) Spent.Add(entry.Key);
            Taken?.Invoke(entry.Tag);
        }

        private static void Create(Ped player, int live)
        {
            var wanted = Entries.Values.Where(e => e.Live == null && e.Next <= Game.GameTime && e.At.DistanceTo2D(player.Position) < Load)
                .OrderBy(e => e.At.DistanceTo2D(player.Position)).Take(MaxProbes).ToList();
            int built = 0;
            foreach (var entry in wanted)
            {
                // Sin hueco no se crea nada: antes se descartan estos coches que los de plazas o los movidos.
                if (!Pools.SceneryVehicleRoom) return;
                if (live >= MaxLive)
                {
                    if (!Swap(player, entry.At.DistanceTo2D(player.Position))) return;
                    live--;
                }
                if (Build(entry, player, out bool wait))
                {
                    live++;
                    if (++built >= 2) return;
                }
                // Esperar a que el jugador mire a otro lado o se aparte no es un fallo: no gasta intentos.
                else if (wait) entry.Next = Game.GameTime + WaitMs;
                else if (++entry.Tries >= MaxTries) Entries.Remove(entry.Key);
            }
        }

        // Con el tope lleno, cede el sitio al coche más lejano que no se vea ni lo lleve el jugador; falso si no hay ninguno.
        private static bool Swap(Ped player, float wanted)
        {
            var ride = player.CurrentVehicle;
            float min = Math.Max(90f, wanted + 30f);
            var far = Entries.Values.Where(e => e.Live != null && e.Live.Exists() && e.Live != ride && !MovedThings.Is(e.Live) && !e.Live.IsOnScreen
                    && e.At.DistanceTo2D(player.Position) > min)
                .OrderByDescending(e => e.At.DistanceTo2D(player.Position)).FirstOrDefault();
            if (far == null) return false;
            far.Live.Delete();
            far.Live = null;
            return true;
        }

        private static bool Build(Entry entry, Ped player, out bool wait)
        {
            wait = false;
            float z = float.IsNaN(entry.At.Z) ? 30f : entry.At.Z;
            bool known = !float.IsNaN(entry.At.Z);
            if (!Spawn.Ground(new Vector3(entry.At.X, entry.At.Y, z), out var ground) && (known || !Spawn.Ground(new Vector3(entry.At.X, entry.At.Y, 100f), out ground)))
            {
                wait = entry.At.DistanceTo2D(player.Position) > GroundWait;
                return false;
            }
            if (known && Math.Abs(ground.Z - entry.At.Z) > 3f) { Entries.Remove(entry.Key); return true; }
            if (Config.CampZones.Blocked(ground)) return false;
            if (MovedThings.Claimed(ground)) { Entries.Remove(entry.Key); return true; }
            if (ground.DistanceTo(player.Position) < 8f || Avoid != null && Avoid(ground) || Spawn.InFace(ground)
                || Function.Call<bool>(Hash.IS_ANY_VEHICLE_NEAR_POINT, ground.X, ground.Y, ground.Z, 2.5f))
            {
                wait = true;
                return false;
            }
            if (Obstructed(ground, entry.Heading)) { Entries.Remove(entry.Key); return true; }
            var random = new Random(entry.Seed);
            var model = Pick(entry.Kind, random, entry.Preferred);
            if (model == null || !model.Request(500)) return false;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("coche de escenario: crear " + model.Hash + " en " + ground);
            var vehicle = World.CreateVehicle(model, ground + new Vector3(0f, 0f, 0.5f), entry.Heading);
            model.MarkAsNoLongerNeeded();
            if (vehicle == null || !vehicle.Exists())
            {
                Rejected++;
                wait = true;
                return false;
            }
            Pools.AddVehicle();
            vehicle.IsPersistent = true;
            if (entry.Kind == BikeKind && UltimoRefugio.Diagnostics.Switches.On("motos_sin_explotar")) BikeSettle.Begin(vehicle);
            vehicle.PlaceOnGround();
            bool monster = MonsterHashes.Contains(model.Hash);
            if (monster) Wreck.Scuff(vehicle, random);
            else if (entry.Kind == BikeKind) Wreck.BreakBike(vehicle, random, FallenBikePercent);
            else Wreck.Break(vehicle, random);
            int paint = Paints[random.Next(Paints.Length)];
            if (!monster) Function.Call(Hash.SET_VEHICLE_COLOURS, vehicle, paint, paint);
            Function.Call(Hash.SET_ENTITY_LOD_DIST, vehicle, 300);
            if (!BikeSettle.IsHeld(vehicle)) vehicle.IsPositionFrozen = false;
            entry.Live = vehicle;
            return true;
        }

        private static Model Pick(int kind, Random random, int preferred)
        {
            if (preferred != 0)
            {
                var wanted = new Model(preferred);
                if (wanted.IsValid && wanted.IsCar) return wanted;
            }
            if (kind == BikeKind) return PickFrom(Bikes, random);
            if (kind == 0 && random.NextDouble() < MonsterChance && PickFrom(Monsters, random) is Model monster) return monster;
            string[] list = kind == 1 ? null : kind == 2 ? Trucks : PickCar(random);
            for (int tries = 0; tries < 4; tries++)
            {
                var model = kind == 1 ? new Model(VehicleHash.Bus) : new Model(list[random.Next(list.Length)]);
                if (model.IsValid && model.IsVehicle) return model;
            }
            return null;
        }

        /// <summary>Clase del turismo abandonado: sobre todo coches corrientes, con una buena parte de lujo, superdeportivos, musculosos, todoterrenos y servicios.</summary>
        private static string[] PickCar(Random random)
        {
            int roll = random.Next(100);
            if (roll < 14) return Vans;
            if (roll < 20) return Luxury;
            if (roll < 26) return Supers;
            if (roll < 32) return Muscle;
            if (roll < 38) return Suvs;
            if (roll < 43) return Compacts;
            if (roll < 47) return Service;
            return Cars;
        }

        // Primer modelo válido de la lista a partir de un punto al azar; nulo si ninguno existe.
        private static Model PickFrom(string[] names, Random random)
        {
            int start = random.Next(names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                var model = new Model(names[(start + i) % names.Length]);
                if (model.IsValid && model.IsVehicle) return model;
            }
            return null;
        }

        // Cuatro rayos bajos contra el mapa: si una pared queda dentro de la huella del coche, la pieza se descarta.
        private static bool Obstructed(Vector3 ground, float heading)
        {
            double angle = heading * Math.PI / 180.0;
            var forward = new Vector3((float)-Math.Sin(angle), (float)Math.Cos(angle), 0f);
            var side = new Vector3(forward.Y, -forward.X, 0f);
            var centre = ground + new Vector3(0f, 0f, 0.9f);
            foreach (var end in new[] { forward * 2.4f, forward * -2.4f, side * 1.2f, side * -1.2f })
                if (World.Raycast(centre, centre + end, IntersectFlags.Map).DidHit) return true;
            return false;
        }

        private static void Prune()
        {
            foreach (var entry in Entries.Values.Where(e => e.Live == null).OrderByDescending(e => e.At.DistanceTo2D(Game.Player.Character.Position)).Take(100).ToList())
                Entries.Remove(entry.Key);
        }

        private static long KeyOf(Vector3 at) => ((long)(int)Math.Round(at.X / GridCell) << 32) ^ (uint)(int)Math.Round(at.Y / GridCell);

        private static Dictionary<int, int> BuildShells()
        {
            var map = new Dictionary<int, int>();
            for (int i = 1; i <= 20; i++)
            {
                foreach (string n in new[] { i.ToString(), "0" + i })
                {
                    map[Game.GenerateHash("prop_rub_carwreck_" + n)] = 0;
                    map[Game.GenerateHash("prop_rub_buswreck_" + n)] = 1;
                    map[Game.GenerateHash("prop_rub_trukwreck_" + n)] = 2;
                }
            }
            return map;
        }
    }
}
