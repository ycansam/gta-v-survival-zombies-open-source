using System;
using System.Linq;

namespace UltimoRefugio.Containers
{
    /// <summary>Qué mueble es un modelo del mapa según su nombre; nulo si no se puede registrar.</summary>
    internal static class ContainerClassifier
    {
        private static readonly string[] Never = { "shadow", "blocker", "elecbox", "sigbox", "phonebox", "alarmbox", "hosebox",
            "lamp", "door", "screen", "fan", "chair", "casino", "book", "clock", "table_mic", "rack" };

        public static ContainerKind? Of(string model)
        {
            string name = (model ?? "").ToLowerInvariant();
            bool Has(params string[] words) => words.Any(w => name.IndexOf(w, StringComparison.Ordinal) >= 0);
            if (name.Length == 0 || Has(Never)) return null;
            if (Has("freez")) return ContainerKind.Freezer;
            if (Has("fridge")) return ContainerKind.Fridge;
            if (Has("_safe") && !Has("safety")) return ContainerKind.Safe;
            if (Has("med_") && Has("cupboard", "cabinet", "box")) return ContainerKind.MedicineCabinet;
            if (Has("wardrobe")) return ContainerKind.Wardrobe;
            if (Has("locker")) return ContainerKind.Locker;
            if (Has("drawer", "deskdraw", "bedtable", "bedsidet", "bedsidecab")) return ContainerKind.Drawers;
            if (Has("desk")) return ContainerKind.Desk;
            if (Has("cupboard", "cabinet")) return ContainerKind.Cabinet;
            if (Has("shelf", "shelves")) return ContainerKind.Shelf;
            if (Has("suitcase", "guncase", "briefcase", "luggage", "_bag")) return ContainerKind.Luggage;
            if (Has("_bin")) return ContainerKind.Bin;
            if (Has("box", "crate", "chest")) return ContainerKind.Box;
            return Has("table", "counter", "bench") ? ContainerKind.Table : (ContainerKind?)null;
        }
    }
}
