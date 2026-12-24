namespace UltimoRefugio.Config
{
    /// <summary>Ajustes del decorado post-apocalíptico (flora, escombros, edificios): se regenera, no se guarda.</summary>
    internal static class DecorSettings
    {
        public const float Cell = 100f, Show = 280f, Forget = 340f, ShowGrass = 210f, ShowTree = 800f, ShowRubble = 300f;
        /// <summary>Hasta dónde llegan las sombras en cascada (multiplicador sobre el valor del juego).</summary>
        public const float ShadowReach = 3.5f;
        // MaxProps es el tope GLOBAL del decorado (praderas incluidas); MeadowCap y TreeCap son sublímites dentro de él.
        // 1200 + el resto del mundo (~350-500) queda bajo DecorCeiling (1700) y este bajo PropBudget (1900); el juego cae con ~2300.
        public const int MaxPerCell = 110, MaxPerBuilding = 14, CreatesPerFrame = 5, DeletesPerFrame = 30, MeadowPerCell = 170;
        public static int MaxProps => CapsSettings.DecorProps(GTA.World.PropCapacity);
        public static int MeadowCap => CapsSettings.Get("decorado_pradera");
        public static int TreeCap => CapsSettings.Get("decorado_arboles");
        /// <summary>El decorado deja de crear al llegar aquí (objetos del mundo): deja 200 de margen al resto de sistemas bajo PropBudget.</summary>
        public static int DecorCeiling => UltimoRefugio.Spawning.PropBudget.Limit - 200;
        /// <summary>Tiempo máximo del decorado por fotograma (crear incluido).</summary>
        public const double BudgetMs = 0.9;

        // Distancia a la que el juego deja de dibujar cada tipo. Corta a propósito: con distancias largas, al girar la cámara
        // entraban cientos de piezas a resolución completa a la vez y el juego se cerraba.
        public const int LodGrass = 130, LodBush = 300, LodTree = 800, LodRubble = 250, LodGrime = 220;

        /// <summary>Hasta dónde se dibuja cada tipo: más allá una pieza no se ve, así que no se crea ni gasta objetos.</summary>
        public static int Lod(UltimoRefugio.Decor.DecorKind kind)
        {
            switch (kind)
            {
                case UltimoRefugio.Decor.DecorKind.Grass:
                case UltimoRefugio.Decor.DecorKind.Weed: return LodGrass;
                case UltimoRefugio.Decor.DecorKind.Bush:
                case UltimoRefugio.Decor.DecorKind.Vine: return LodBush;
                case UltimoRefugio.Decor.DecorKind.Tree: return LodTree;
                default: return LodRubble;
            }
        }

        /// <summary>
        /// Caos de autopista: por cada celda de 100 m con autopista se intentan ChaosWrecks coches/camiones/motos destrozados (vehículos reales,
        /// ScenicCars) y ChaosProps objetos de accidente (conos, barreras, neumáticos, cajas); ChaosIntensity los multiplica.
        /// ChaosCap limita las piezas por celda y ChaosLiveCap las vivas de toda la capa (dentro de MaxProps).
        /// </summary>
        public const int ChaosWrecks = 7, ChaosProps = 14, ChaosCap = 40, ChaosLiveCap = 140;
        public const float ChaosIntensity = 1f;
        /// <summary>Piezas de caos que el tope global MaxProps les reserva; EvictPerSweep: retiradas de pradera/flora por barrido para respetarlo.</summary>
        public const int ChaosReserve = 120, EvictPerSweep = 20, ProbesPerFrame = 15;
        /// <summary>Espera (ms) de una pieza que debe aguardar (jugador mirando, coche cerca) sin gastar intentos.</summary>
        public const int WaitMs = 800;
        /// <summary>Los coches de caos solo se ofrecen a ScenicCars a menos de esta distancia (m).</summary>
        public const float WreckOffer = 350f;

        public static bool Chaos = true;

        public static bool Flora = true, Rubble = true, Buildings = true, RoadGrowth = true, Trees = true, Vines = true, Meadows = true;

        private static int _step;

        /// <summary>Apaga familias del decorado desde interruptores.txt (d_flora, d_escombros, d_edificios, d_calle, d_arboles, d_lianas, d_pradera, autopista_caos) para bisecar cierres.</summary>
        public static void ApplySwitches()
        {
            Flora = UltimoRefugio.Diagnostics.Switches.On("d_flora");
            Rubble = UltimoRefugio.Diagnostics.Switches.On("d_escombros");
            Buildings = UltimoRefugio.Diagnostics.Switches.On("d_edificios");
            RoadGrowth = UltimoRefugio.Diagnostics.Switches.On("d_calle");
            Trees = UltimoRefugio.Diagnostics.Switches.On("d_arboles");
            Vines = UltimoRefugio.Diagnostics.Switches.On("d_lianas");
            Meadows = UltimoRefugio.Diagnostics.Switches.On("d_pradera");
            Chaos = UltimoRefugio.Diagnostics.Switches.On("autopista_caos");
        }

        /// <summary>Todo, Sin flora, Sin escombros, Sin edificios, Nada, Sin hierba en calles, Sin arboles grandes, Sin praderas.</summary>
        public static void Cycle()
        {
            _step = (_step + 1) % 8;
            Flora = _step != 1 && _step != 4;
            Rubble = _step != 2 && _step != 4;
            Buildings = _step != 3 && _step != 4;
            RoadGrowth = _step != 4 && _step != 5;
            Trees = _step != 1 && _step != 4 && _step != 6;
            Vines = _step != 1 && _step != 4;
            Meadows = _step != 4 && _step != 7;
        }

        public static string State() =>
            "Decorado: " + (_step == 0 ? "todo" : _step == 1 ? "sin flora" : _step == 2 ? "sin escombros" : _step == 3 ? "sin edificios" : _step == 4 ? "nada" : _step == 5 ? "Sin hierba en calles" : _step == 6 ? "Sin arboles grandes" : "Sin praderas");
    }
}
