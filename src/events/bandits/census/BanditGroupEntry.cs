namespace UltimoRefugio.Events.Bandits.Census
{
    /// <summary>Un grupo de bandidos sin cuerpo: dónde anda y cómo es.</summary>
    internal sealed class BanditGroupEntry
    {
        public int Id;
        public float X, Y, Z, Heading;
        /// <summary>Cuántos quedan vivos.</summary>
        public int Size;
        public int Rarity, Cars;
        /// <summary>Falso: persigue en coche o, a pie, espera emboscado.</summary>
        public bool Patrol;
        public bool Leader = true;

        /// <summary>Tiene cuerpo ahora mismo (no se guarda).</summary>
        public bool Live;
        public int NotBefore;
    }
}
