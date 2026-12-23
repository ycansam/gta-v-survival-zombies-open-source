namespace UltimoRefugio.Actions
{
    /// <summary>De todo lo que hay abierto o en marcha, el estado que manda.</summary>
    internal static class StateResolver
    {
        public static GameState Resolve(StateFlags f)
        {
            var best = GameState.Free;
            void Take(bool on, GameState state)
            {
                if (on && StateTable.Priority(state) > StateTable.Priority(best)) best = state;
            }
            Take(f.Dead, GameState.Dead);
            Take(f.Loading, GameState.Loading);
            Take(f.Creating, GameState.Creating);
            Take(f.Cinematic, GameState.Cinematic);
            Take(f.Sleeping, GameState.Sleeping);
            Take(f.Dropdown, GameState.Dropdown);
            Take(f.Menu, GameState.Menu);
            Take(f.Upgrading, GameState.Upgrading);
            Take(f.Hiring, GameState.Hiring);
            Take(f.Talking, GameState.Talking);
            Take(f.Trading, GameState.Trading);
            Take(f.Looting, GameState.Looting);
            Take(f.Inventory, GameState.Inventory);
            Take(f.Journal, GameState.Journal);
            Take(f.Repairing, GameState.Repairing);
            Take(f.Armoring, GameState.Armoring);
            Take(f.Searching, GameState.Searching);
            Take(f.Resting, GameState.Resting);
            Take(f.Unjamming, GameState.Unjamming);
            return best;
        }
    }
}
