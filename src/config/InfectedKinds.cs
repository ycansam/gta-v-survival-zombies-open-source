namespace UltimoRefugio.Config
{
    internal sealed class InfectedKind
    {
        private InfectedKind(int health, int damage, float speed, bool screams, int knockChance)
        {
            Health = health;
            Damage = damage;
            Speed = speed;
            Screams = screams;
            KnockChance = knockChance;
        }

        public int Health { get; }
        public int Damage { get; }
        public float Speed { get; }
        public bool Screams { get; }
        /// <summary>Probabilidad, por golpe, de tirar al suelo.</summary>
        public int KnockChance { get; }

        public static readonly InfectedKind Walker = new InfectedKind(220, 5, 1f, false, 4);
        public static readonly InfectedKind Runner = new InfectedKind(190, 4, 3f, false, 15);
        public static readonly InfectedKind Brute = new InfectedKind(900, 18, 1.4f, false, 55);
        public static readonly InfectedKind Screamer = new InfectedKind(200, 3, 1f, true, 0);

        /// <summary>Reparto: 70 % caminantes, 22 % corredores, 4 % brutos, 4 % gritones.</summary>
        public static InfectedKind Pick(int roll) =>
            roll < 70 ? Walker : roll < 92 ? Runner : roll < 96 ? Brute : Screamer;
    }
}
