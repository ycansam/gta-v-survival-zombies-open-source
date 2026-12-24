using GTA;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Config
{
    /// <summary>Ajustes de los bandidos: cuántos hay, cómo piensan y cuándo huyen de los infectados. Interruptor: bandidos_listos.</summary>
    internal static partial class BanditSettings
    {
        public const string Switch = "bandidos_listos";

        /// <summary>Factor de subida (+30 %) de los topes de vehículos y los umbrales de ciudad.</summary>
        public const float Boost = 1.3f;
        /// <summary>Icono propio de los bandidos (antes Enemy/rojo, que se confundía con los infectados rojos): distinto sprite y color que los puntos de infectados.</summary>
        public const BlipSprite MarkSprite = BlipSprite.Enemy;
        public const BlipColor MarkColor = BlipColor.Orange;
        /// <summary>Interruptor de los avisos en pantalla de bandidos cercanos (apagado por defecto).</summary>
        public static bool Warnings => Switches.Opt("avisos_bandidos");
        /// <summary>Tope de rendimiento: bandidos vivos y vehículos de bandidos a la vez.</summary>
        public const int MaxBanditPeds = 30,MaxBanditVehicles = (int)(8 * Boost);
        public const int DangerBonusHigh = 3, DangerBonusMid = 1; // ciudades (cupo alto): un bandido más por grupo
        public const int QuotaHigh = (int)(130 / Boost * DensitySettings.ZombieReduction), QuotaMid = (int)(70 / Boost * DensitySettings.ZombieReduction); // umbrales previos escalados con la reducción
        /// <summary>Un bandido nuevo cada tanto, para no crear el grupo en un solo fotograma.</summary>
        public const int SpawnStepMs = 400;


        public static readonly int[] AccuracyBonus = { 0, 3, 6, 10, 14 };
        public static readonly int[] HealthBonus = { 0, 0, 25, 50, 100 };
        public static readonly int[] Armour = { 0, 0, 20, 50, 100 };
        /// <summary>Vehículos por rareza: de transporte a protegidos/de combate.</summary>
        public static readonly string[][] Vehicles =
        {
            new[] { "Rebel2", "GBurrito", "Bison", "Sandking" },
            new[] { "Rebel2", "Dubsta3", "Sandking", "Mesa3" },
            new[] { "Dubsta3", "Mesa3", "Technical", "Kuruma2" },
            new[] { "Technical", "Kuruma2", "Insurgent", "Mesa3" },
            new[] { "Insurgent", "Technical", "Kuruma2", "Mesa3" },
        };
        public static readonly string[][] Models =
        {
            new[] { "g_m_y_lost_01", "g_m_y_ballaeast_01", "g_m_y_famca_01", "g_m_y_mexgoon_01", "g_m_y_salvagoon_01" },
            new[] { "g_m_y_lost_02", "g_m_y_mexgoon_02", "g_m_y_salvagoon_02", "g_m_y_armgoon_02", "g_m_y_korean_01" },
            new[] { "g_m_m_chigoon_01", "g_m_m_armgoon_01", "g_m_y_korean_02", "g_m_y_pologoon_01" },
            new[] { "g_m_m_chigoon_02", "g_m_m_armgoon_01", "s_m_m_armoured_01", "g_m_m_korboss_01" },
            new[] { "s_m_m_armoured_02", "s_m_y_blackops_01", "s_m_y_blackops_02" },
        };
        /// <summary>Jefe del grupo (primer ocupante) por rareza; si el modelo no existe se usa uno normal.</summary>
        public static readonly string[] LeaderModel = { null, "g_m_m_armboss_01", "g_m_m_mexboss_01", "g_m_m_chiboss_01", "s_m_y_blackops_03" };
        public static readonly WeaponHash[][] Weapons =
        {
            new[] { WeaponHash.Pistol, WeaponHash.Bat, WeaponHash.Revolver, WeaponHash.MicroSMG },
            new[] { WeaponHash.MicroSMG, WeaponHash.SawnOffShotgun, WeaponHash.Revolver, WeaponHash.PumpShotgun },
            new[] { WeaponHash.AssaultRifle, WeaponHash.PumpShotgun, WeaponHash.SMG, WeaponHash.CarbineRifle },
            new[] { WeaponHash.CarbineRifle, WeaponHash.AssaultRifle, WeaponHash.CombatMG, WeaponHash.SMG },
            new[] { WeaponHash.SpecialCarbine, WeaponHash.CombatMG, WeaponHash.SniperRifle, WeaponHash.HeavyShotgun },
        };
        public static readonly WeaponHash[] LeaderWeapon =
            { WeaponHash.Pistol, WeaponHash.PumpShotgun, WeaponHash.CarbineRifle, WeaponHash.CombatMG, WeaponHash.SpecialCarbine };

        // Comportamiento de grupo: patrulla, líder y seguidores.
        public const float DetectRadius = 55f;
        public const int PatrolStepMs = 4000;
        public const float PatrolMin = 25f, PatrolMax = 60f, FollowDistance = 2.5f, ConvoyGap = 12f;
        public const float VehicleSpeed = 14f;

        // Puntería moderada, sin aimbot.
        public const int AccuracyMin = 14, AccuracyMax = 28, ShootRate = 70;

        // Táctica.
        public const float AlertRadius = 40f;
        public const int FlankEveryMs = 7000, FlankReturnMs = 4500;
        public const float FlankMin = 18f, FlankMax = 70f, FlankSide = 20f;
        public const float WoundedFraction = 0.35f;
        public const int CoverMs = 6000, WoundedCooldownMs = 10000;
        public const int ThinkMs = 1200;

        // Huida ante los infectados.
        public const int CheckMs = 700;
        public const float PressureRadius = 25f, NearRadius = 20f, HurtNear = 8f;
        public const int PanicCount = 6;
        /// <summary>Hay inferioridad si los infectados cercanos superan a los bandidos vivos por este factor.</summary>
        public const float OutnumberFactor = 1.5f;
        public const int FewLeft = 1;             // con tantos o menos vivos (y grupo de 3+) huyen
        public const float FleeMin = 80f, FleeMax = 200f;
        public const int FleeTries = 10;
        public const float ArriveRadius = 15f, VehicleBoard = 35f;
        public const int FleeMaxMs = 45000, StuckCheckMs = 8000, MaxRetries = 2, CooldownMs = 20000;
    }
}
