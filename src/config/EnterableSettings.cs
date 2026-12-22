namespace UltimoRefugio.Config
{
    /// <summary>Ajustes de los sitios entrables (casitas del radar, flecha, aviso, botín y carga de IPL).</summary>
    internal static class EnterableSettings
    {
        /// <summary>Claves de `interruptores.txt`.</summary>
        public const string Switch = "sitios_entrables", SwitchOnline = "interiores_online", SwitchHouses = "sitios_casas";

        public const float BlipRadius = 250f, MarkerRadius = 40f, DoorReach = 2f, ExitReach = 2.5f, IplNear = 80f, IplFar = 160f, ScanRadius = 60f;
        public const int MaxBlips = 40, BlipsPerStep = 4, MaxGenerated = 60, RefillMs = 1500000, ScanMs = 3000, FadeMs = 450, LoadMs = 3500, ExitLockMs = 1500, EmergencyHoldMs = 1500;
        /// <summary>Elementos de botín o infectados que se crean por llamada de actualización (cada 500 ms).</summary>
        public const int LootPerStep = 1;

        /// <summary>Puertas de casa conocidas del mundo base (sin verificar): se buscan con GET_CLOSEST_OBJECT_OF_TYPE.</summary>
        public static readonly string[] HouseDoorModels = { "v_ilev_fh_frontdoor", "v_ilev_ml_door1", "v_ilev_trevtraildr" };
    }
}
