namespace UltimoRefugio.Config
{
    /// <summary>Qué se está registrando.</summary>
    internal enum SearchKind { Corpse, Glovebox, Crate, Trunk, Furniture, Safe }

    /// <summary>Cuánto se tarda en registrar: nada, es instantáneo. Registrar no hace ruido.</summary>
    internal static class SearchSettings
    {
        private const int BaseMs = 0;

        public static int Ms(SearchKind kind) =>
            System.Math.Max(0, (int)(BaseMs * LootTuning.Get("tiempo_busqueda") * LootTuning.Get("tiempo_", kind)));
    }
}
