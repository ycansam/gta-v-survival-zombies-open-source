namespace UltimoRefugio.FirstPerson
{
    internal enum Gait { Still, Stroll, Walk, Run, Sprint, Crouch }

    /// <summary>Lo que el mod ya sabe del superviviente y la primera persona solo consulta.</summary>
    internal struct Vitals
    {
        /// <summary>Peso llevado entre el máximo (0 a 1).</summary>
        public float Load;
        public float Food, Water;
    }

    /// <summary>Foto del cuerpo en este fotograma.</summary>
    internal struct BodyState
    {
        public Gait Gait;
        /// <summary>Vida por encima de la muerte, 0 a 1.</summary>
        public float Health;
        public float Load, Exertion;
        public bool Aiming, Shooting, Starved;
        /// <summary>Trepando, saltando, cayendo, nadando o por los suelos: manda la animación del juego.</summary>
        public bool Busy;

        public bool Injured => Health < 0.35f;
        public bool Heavy => Load > 0.85f;
        public bool Exhausted => Exertion > 0.7f;
    }
}
