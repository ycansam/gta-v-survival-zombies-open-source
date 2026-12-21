namespace UltimoRefugio.Config
{
    /// <summary>Ajustes del decorado post-apocalíptico (flora, escombros, edificios): se regenera, no se guarda.</summary>
    internal static class DecorSettings
    {
        public const float Cell = 100f, Show = 280f, Forget = 340f, ShowGrass = 210f, ShowTree = 800f, ShowRubble = 300f;
        /// <summary>Hasta dónde llegan las sombras en cascada (multiplicador sobre el valor del juego).</summary>
        public const float ShadowReach = 3.5f;
        public const int MaxProps = 1000, MaxPerCell = 110, MaxPerBuilding = 14, CreatesPerFrame = 5, DeletesPerFrame = 30, WorldPropCeiling = UltimoRefugio.Spawning.PropBudget.Limit, MeadowPerCell = 170, MeadowCap = 1250, TreeCap = 170;
        public const double BudgetMs = 0.9;

        // Distancia a la que el juego deja de dibujar cada tipo: el detalle baja con la lejanía (árboles hasta 800 m, escasos con la lejanía).
        public const int LodGrass = 130, LodBush = 300, LodTree = 800, LodRubble = 250, LodGrime = 220;

        public static bool Flora = true, Rubble = true, Buildings = true, RoadGrowth = true, Trees = true, Vines = true, Meadows = true;

        private static int _step;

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
