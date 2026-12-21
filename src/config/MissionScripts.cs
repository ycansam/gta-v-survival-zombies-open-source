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
            "range_modern", "range_modern_mp", "carwash1", "carwash2", "chop",
            "tonya1", "tonya2", "tonya3", "tonya4", "tonya5", "thelastone", "hunting1", "hunting2", "paparazzo1", "paparazzo2",
            "paparazzo3", "paparazzo3a", "paparazzo3b", "paparazzo4", "rampage1", "rampage2", "rampage3", "rampage4", "rampage5",
            "extreme1", "extreme2", "extreme3", "extreme4", "hao1", "josh1", "josh2", "josh3", "josh4", "maude1", "minute1",
            "minute2", "minute3", "nigel1", "nigel1a", "nigel1b", "nigel1c", "nigel1d", "nigel2", "nigel3", "omega1", "omega2",
            "barry1", "barry2", "barry3", "barry3a", "barry3c", "barry4", "abigail1", "abigail2", "dreyfuss1", "epsilon1",
            "epsilon2", "epsilon3", "epsilon4", "epsilon5", "epsilon6", "epsilon7", "epsilon8", "drunk", "stunt_plane_races",
            // Carreras (calle, todoterreno, mar, aire, triatlón) y tráfico (aire y tierra)
            "streetrace_01", "streetrace_02", "streetrace_03", "streetrace_04", "streetrace_05", "streetrace_06",
            "offroad_races", "road_races", "sea_races", "air_races", "tri_races", "triathlon1", "triathlon2", "triathlon3",
            "trafficking_air", "trafficking_ground", "trafficking_settings", "gunrunning", "bailbond_launcher",
            // Misiones de historia (el script de cada una; el flow_controller no se toca)
            "prologue1", "armenian1", "armenian2", "armenian3", "family1", "family1taxi", "family2", "family3", "family4",
            "family5", "family6", "franklin0", "franklin1", "franklin2", "lamar1", "lester1", "martin1", "michael1", "michael2",
            "michael3", "michael4", "trevor1", "trevor2", "trevor3", "trevor4", "carsteal1", "carsteal2", "carsteal3",
            "carsteal4", "chinese1", "chinese2", "exile1", "exile2", "exile3", "fbi1", "fbi2", "fbi3", "fbi4", "fbi4_intro",
            "fbi4_prep1", "fbi4_prep2", "fbi4_prep3", "fbi4_prep3amb", "fbi4_prep4", "fbi4_prep5", "fbi5a", "finale1",
            "finale2", "finale2a", "finale2b", "finale2intro", "finalea", "finaleb", "finalec", "finale_endgame", "finale_heist",
            "finale_heist_prepa", "finale_heist_prepb", "finale_heist_prepc", "finale_heist_prepd", "finale_heist_prep_c",
            "finale_credits", "jewelry_heist", "jewelry_prep1a", "jewelry_prep1b", "jewelry_prep2a", "jewelry_prep2b",
            "jewelry_setup1", "agency_heist1", "agency_heist2", "agency_heist3a", "agency_heist3b", "agency_prep1",
            "agency_prep2amb", "docks_heista", "docks_heistb", "docks_prep1", "docks_prep2b", "docks_setup", "rural_bank_heist",
            "rural_bank_prep1", "rural_bank_setup", "paletoscore", "solomon1", "solomon2", "solomon3", "solomon5",
            "assassin_bus", "assassin_construction", "assassin_hooker", "assassin_multi", "assassin_valet", "michael1_intro",
            "mission_stat_watcher", "mission_repeat_controller", "mission_race",
            // Eventos aleatorios originales
            "re_abandonedcar", "re_accident", "re_armybase", "re_arrests", "re_atmrobbery", "re_bikethief", "re_border",
            "re_burials", "re_bus_tours", "re_cartheft", "re_chasethieves", "re_crashrescue", "re_cultshootout",
            "re_dealgonewrong", "re_domestic", "re_drunkdriver", "re_duel", "re_gangfight", "re_gang_intimidation",
            "re_getaway_driver", "re_hitch_lift", "re_homeland", "re_lossantosintl", "re_lured", "re_monkey", "re_paparazzo",
            "re_pickpocket", "re_prison", "re_prisonerlift", "re_prisonvanbreak", "re_rescuehostage", "re_securityvan",
            "re_seaplane", "re_shoprobbery", "re_snatched", "re_stag_do", "re_yetarian", "random_events", "randomchar_controller",
            // Servicios de vigilante, ambulancia, bomberos, taxi y autoestop
            "vigilante", "ambulance", "ambulance_department", "firetruck", "fire_department", "taxi_service", "taxi_clowncar",
            "taxi_cutyouin", "taxi_deadline", "taxi_followcar", "taxi_gotyounow", "taxi_gotyourback", "taxi_needexcitement",
            "taxi_procedural", "taxi_takeiteasy", "taxi_hotpursuit", "hitch_lift_launcher",
            // Ofertas de Simeon y sustitutos de coches, llamadas y mensajes de misión
            "simeon_exports", "car_steal_simeon", "carsteal_launcher", "emailer", "mission_phone_calls",
            "phonecall_controller", "emergencycall_launcher", "bootycallhandler", "bootycall_controller", "friendactivity",
            "friend_controller",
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
            // Carrera (bandera), actividades y eventos sin verificar en juego
            315, 309, 310, 311, 313, 314, 317,
        };

        /// <summary>Nombres con comodín final (prefijo*) de scripts que nunca se tocan aunque coincidan con la lista.</summary>
        public static bool IsProtected(string name)
        {
            foreach (var n in Never)
            {
                if (n.EndsWith("*") ? name.StartsWith(n.Substring(0, n.Length - 1)) : n == name) return true;
            }
            return false;
        }
    }
}
