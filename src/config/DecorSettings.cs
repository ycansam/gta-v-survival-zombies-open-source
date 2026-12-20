namespace UltimoRefugio.Config
{
    /// <summary>Ajustes del decorado post-apocalíptico (flora, escombros, edificios): se regenera, no se guarda.</summary>
    internal static class DecorSettings
    {
        public const float Cell = 100f, Show = 380f, Forget = 460f, ShowGrass = 380f, ShowTree = 300f, ShowRubble = 220f;
        public const int MaxProps = 1100, MaxPerCell = 160, MaxPerBuilding = 20, CreatesPerFrame = 8, DeletesPerFrame = 30, WorldPropCeiling = 6000, MeadowPerCell = 320, MeadowCap = 3000, TreeCap = 60;
        public const double BudgetMs = 1.5;

        // Distancia a la que el juego deja de dibujar cada tipo.
        public const int LodGrass = 130, LodBush = 160, LodTree = 250, LodRubble = 100, LodGrime = 120;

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
