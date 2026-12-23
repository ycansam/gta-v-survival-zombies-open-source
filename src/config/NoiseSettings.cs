namespace UltimoRefugio.Config
{
    /// <summary>Alcances de cada ruido en metros y de día; de noche llegan más lejos.</summary>
    internal static class NoiseSettings
    {
        public const float Silenced = 0f, Pistol = 156f, Smg = 192f, Shotgun = 228f, Rifle = 276f, Sniper = 360f, Explosion = 384f;
        /// <summary>Factor sobre el ruido de los disparos del jugador (-45 %); silenciador y lluvia multiplican encima.</summary>
        public const float PlayerShotScale = 0.44f;
        /// <summary>Factor sobre el ruido del motor del coche del jugador (-24 %).</summary>
        public const float VehicleEngineNoiseScale = 0.76f;
        public const float Scream = 48f, Horn = 72f, Crash = 54f, Gunfire = 120f, Siege = 228f;
        /// <summary>Pelear cuerpo a cuerpo: el golpe al aire y el que da en un infectado.</summary>
        public const float MeleeSwing = 45f, MeleeHit = 70f;
        /// <summary>Desde este alcance un ruido del jugador es fuerte: lo siguen aunque no vean.</summary>
        public const float Strong = 22f;
        /// <summary>Llamada de grupo: quien golpea a una presa avisa a los demás (no es ruido del jugador).</summary>
        public const float PackCall = 45f, PackRallyRadius = 35f, PackSwarmRange = 120f, PackAttackRange = 6f, PackMaxSpeed = 6.9f;
        public const int PackEveryMs = 700, PackMaxPerSecond = 6, PackMaxNoises = 6, PackSilenceMs = 6000;
        public const float NightCarry = 1.3f, Merge = 12f, ExplosionWatch = 40f, CrashSpeed = 6f, CrashDent = 15f;
        public const int LingerMs = 3000, ScreamCooldownMs = 20000, MaxNoises = 12, MeleeCooldownMs = 400;
    }
}
