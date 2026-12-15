namespace UltimoRefugio.Config
{
    /// <summary>Alcances de cada ruido en metros y de día; de noche llegan más lejos.</summary>
    internal static class NoiseSettings
    {
        public const float Silenced = 15f, Pistol = 70f, Smg = 85f, Shotgun = 100f, Rifle = 120f, Sniper = 150f, Explosion = 190f;
        public const float Scream = 65f, Horn = 60f, Crash = 45f, Gunfire = 100f, Siege = 190f;
        public const float NightCarry = 1.3f, Merge = 12f, ExplosionWatch = 40f, CrashSpeed = 6f, CrashDent = 15f;
        public const int LingerMs = 3000, ScreamCooldownMs = 20000, MaxNoises = 12;
    }
}
