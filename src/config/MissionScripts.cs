namespace UltimoRefugio.Config
{
    /// <summary>
    /// Scripts del juego original que lanzan misiones, extraños y actividades, y sprites de sus blips.
    /// Los nombres salen de los scripts descompilados de GTA V; los que no existan se ignoran al no tener hilos.
    /// Sprites: docs.fivem.net/docs/game-references/blips (sin verificar en juego).
    /// </summary>
    internal static class MissionScripts
    {
        public static readonly string[] Terminate =
        {
            // Lanzadores de extraños y locos
            "launcher_abigail", "launcher_barry", "launcher_dreyfuss", "launcher_epsilon", "launcher_extreme1",
            "launcher_extreme2", "launcher_extreme3", "launcher_extreme4", "launcher_fanatic1", "launcher_fanatic2",
            "launcher_fanatic3", "launcher_hao", "launcher_hunting_ambient", "launcher_josh", "launcher_maude",
            "launcher_minute", "launcher_nigel", "launcher_omega", "launcher_paparazzo", "launcher_rampage",
            "launcher_tonya", "launcher_thelastone", "launcher_stunts", "launcher_pilotschool", "launcher_tennis",
            "launcher_golf", "launcher_darts", "launcher_shootingrange", "launcher_triathlon", "launcher_towing",
            "launcher_taxi", "launcher_yoga", "launcher_cinema", "launcher_hitch_lift", "launcher_trevor_pet_names",
            // Disparadores de misiones de historia (el flow_controller no se toca)
            "mission_triggerer_a", "mission_triggerer_b", "mission_triggerer_c", "mission_triggerer_d",
            "friends_controller", "friends_random_character",
            // Actividades y secundarias
            "golf", "tennis", "darts", "shooting_range", "stripclub", "stripperhome", "taxiservice", "taxilauncher",
            "towing", "pilot_school", "triathlon", "hitch_lift", "fairgroundhub", "yoga", "cinema", "heist_board",
        };

        /// <summary>Nunca se terminan: rompen cambio de personaje, guardado, tiempo/mundo o tiendas.</summary>
        public static readonly string[] Never =
        {
            "main", "main_persistent", "flow_controller", "standard_global_init", "startup", "player_controller",
            "player_controller_b", "respawn_controller", "stats_controller", "savegame_bed", "selector",
            "cellphone_controller", "shop_controller", "candidate_controller", "controller_ambientarea", "ambient_*",
        };

        // Golf, tenis, dardos, galería de tiro, triatlón, striptease, atraco, misión 1 y 2, acrobacias, caza, carrera,
        // personaje aleatorio, grúa (2), escuela de vuelo, cine, yoga, rampage, Epsilon, fanático.
        public static readonly int[] BlipSprites =
        {
            109, 122, 103, 119, 126, 121, 59, 294, 295, 487, 141, 308, 66, 68, 316, 90, 135, 197, 84, 206, 405,
        };
    }
}
