namespace UltimoRefugio.Actions
{
    /// <summary>Qué está haciendo el jugador. Solo hay un estado a la vez: el de más prioridad.</summary>
    internal enum GameState
    {
        Free, Searching, Repairing, Armoring, Journal, Inventory, Looting, Trading, Talking, Hiring, Upgrading,
        Menu, Dropdown, Sleeping, Resting, Unjamming, Cinematic, Creating, Loading, Dead,
    }

    /// <summary>Lo que hay abierto o en marcha ahora mismo; lo rellena el mod cada vez que se pregunta.</summary>
    internal struct StateFlags
    {
        public bool Dead, Loading, Creating, Cinematic, Sleeping, Resting, Unjamming, Dropdown, Menu, Upgrading, Hiring,
            Talking, Trading, Looting, Inventory, Journal, Searching, Repairing, Armoring;
    }
}
