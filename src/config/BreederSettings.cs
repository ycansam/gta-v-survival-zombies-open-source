namespace UltimoRefugio.Config
{
    /// <summary>
    /// Los criadores: los infectados especiales de cada nido. Mientras vivan, el nido cría; con los tres muertos se puede quemar.
    /// </summary>
    internal static class BreederSettings
    {
        public const int Count = 3;

        /// <summary>Vida del juego (se muere al bajar de 100) y blindaje: unos 1900 puntos de daño en total.</summary>
        public const int Health = 1800, Armor = 200;
        /// <summary>Daño por zarpazo (un bruto hace 18) y probabilidad de tumbar.</summary>
        public const int Damage = 28, KnockChance = 65;
        public const float Speed = 1.2f;

        /// <summary>Por orden de preferencia; ningún otro personaje del mod usa estos modelos.</summary>
        public static readonly string[] Models = { "u_m_y_juggernaut_01", "s_m_y_prismuscl_01", "g_m_m_chemwork_01" };
        /// <summary>Andar pesado, de blindaje integral.</summary>
        public const string Walk = "anim_group_move_ballistic";

        /// <summary>Más lejos que esto de su nido vuelven; dejan de volver al llegar a <see cref="Home"/>.</summary>
        public const float Leash = 35f, Home = 12f;
        /// <summary>Con el jugador tan cerca no le dan la espalda.</summary>
        public const float Cornered = 8f;

        /// <summary>Aparecen con el jugador a esta distancia del nido como mucho (antes puede no haber suelo cargado).</summary>
        public const float SpawnRange = 150f;
        public const float SpawnMin = 2f, SpawnMax = 6f, SpawnClear = 6f;
        /// <summary>Si por un fallo del juego acaban así de lejos o hundidos, se vuelven a crear en el nido.</summary>
        public const float Lost = 90f, Sunk = 8f;
        /// <summary>Reintentos de creación: a partir de <see cref="PlainAfter"/> vale un cuerpo cualquiera; agotados, no se exige.</summary>
        public const int RetryMs = 500, PlainAfter = 10, MaxAttempts = 30;

        /// <summary>Distancia del rótulo con la vida y del resplandor.</summary>
        public const float NameRange = 30f, GlowRange = 80f;
        public const float BlipScale = 1.1f;
    }
}
