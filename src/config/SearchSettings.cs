namespace UltimoRefugio.Config
{
    /// <summary>Qué se está registrando.</summary>
    internal enum SearchKind { Corpse, Glovebox, Crate, Trunk, Furniture, Safe }

    /// <summary>Cuánto se tarda en registrar cada cosa y hasta dónde se oye (metros).</summary>
    internal static class SearchSettings
    {
        public static (int Ms, float Noise) Of(SearchKind kind)
        {
            var (ms, noise) = Base(kind);
            return (System.Math.Max(200, (int)(ms * LootTuning.Get("tiempo_busqueda") * LootTuning.Get("tiempo_", kind))), noise * LootTuning.Get("ruido_busqueda"));
        }

        private static (int Ms, float Noise) Base(SearchKind kind)
        {
            switch (kind)
            {
                case SearchKind.Corpse: return (2500, 6f);
                case SearchKind.Glovebox: return (2000, 6f);
                case SearchKind.Crate: return (4000, 12f);
                case SearchKind.Trunk: return (4000, 14f);
                case SearchKind.Safe: return (10000, 26f);
                default: return (3000, 8f);
            }
        }
    }
}
