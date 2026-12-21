namespace UltimoRefugio.Companion
{
    /// <summary>Lo que hace el perro; de mayor a menor prioridad, como las decide <see cref="DogBrain"/>.</summary>
    internal enum DogState
    {
        /// <summary>Viaja sentado en el vehículo del jugador (animaciones).</summary>
        Riding,
        /// <summary>Esperando oculto a que el jugador baje del vehículo.</summary>
        Waiting,
        /// <summary>Pegado al jugador: sigilo o herido grave. No ataca.</summary>
        Close,
        /// <summary>El jugador huye: corre con él sin pelear.</summary>
        FleeWith,
        /// <summary>Se lanza contra el infectado elegido.</summary>
        Attack,
        /// <summary>Sigue al jugador.</summary>
        Follow
    }
}
