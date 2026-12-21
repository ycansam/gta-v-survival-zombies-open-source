using System.Collections.Generic;

namespace UltimoRefugio.Config
{
    /// <summary>Un vehículo del taller Mad Max: modelo del juego, nombre de reserva y gama (decide el precio).</summary>
    internal sealed class MadMaxEntry
    {
        public MadMaxEntry(string model, string fallbackName, int tier)
        {
            Model = model;
            FallbackName = fallbackName;
            Tier = tier;
        }

        public string Model { get; }
        public string FallbackName { get; }
        public int Tier { get; }
        public (string Id, int Count)[] Cost => MadMaxCatalog.Prices[Tier];
    }

    /// <summary>
    /// Vehículos apocalípticos del taller y sus precios en materiales (todos mayores que una reparación normal: grave = 4 chatarra,
    /// 2 piezas de coche, 1 de motor). Los modelos que no existan en esta versión del juego se descartan al abrir la tienda.
    /// </summary>
    internal static class MadMaxCatalog
    {
        /// <summary>Gama 0 motos y ligeros, 1 coches, 2 pesados.</summary>
        public static readonly (string Id, int Count)[][] Prices =
        {
            new[] { ("scrap", 30), ("car_parts", 8), ("engine_part", 3), ("metal_sheet", 4) },
            new[] { ("scrap", 45), ("car_parts", 12), ("engine_part", 4), ("metal_sheet", 8) },
            new[] { ("scrap", 70), ("car_parts", 18), ("engine_part", 6), ("metal_sheet", 14) },
        };

        public static readonly IReadOnlyList<MadMaxEntry> All = new[]
        {
            new MadMaxEntry("deathbike", "Death Bike", 0), new MadMaxEntry("deathbike2", "Death Bike Futurista", 0), new MadMaxEntry("deathbike3", "Death Bike Pesadilla", 0),
            new MadMaxEntry("issi4", "Issi Apocalipsis", 0), new MadMaxEntry("issi5", "Issi Pesadilla", 0), new MadMaxEntry("issi6", "Issi Futurista", 0),
            new MadMaxEntry("slamvan4", "Slamvan Apocalipsis", 1), new MadMaxEntry("slamvan5", "Slamvan Pesadilla", 1), new MadMaxEntry("slamvan6", "Slamvan Futurista", 1),
            new MadMaxEntry("impaler2", "Impaler Apocalipsis", 1), new MadMaxEntry("impaler3", "Impaler Pesadilla", 1), new MadMaxEntry("impaler4", "Impaler Futurista", 1),
            new MadMaxEntry("imperator", "Imperator Apocalipsis", 1), new MadMaxEntry("imperator2", "Imperator Pesadilla", 1), new MadMaxEntry("imperator3", "Imperator Futurista", 1),
            new MadMaxEntry("zr380", "ZR380 Apocalipsis", 1), new MadMaxEntry("zr3802", "ZR380 Pesadilla", 1), new MadMaxEntry("zr3803", "ZR380 Futurista", 1),
            new MadMaxEntry("dominator4", "Dominator Apocalipsis", 1), new MadMaxEntry("dominator5", "Dominator Pesadilla", 1), new MadMaxEntry("dominator6", "Dominator Futurista", 1),
            new MadMaxEntry("cerberus", "Cerberus Apocalipsis", 2), new MadMaxEntry("cerberus2", "Cerberus Pesadilla", 2), new MadMaxEntry("cerberus3", "Cerberus Futurista", 2),
            new MadMaxEntry("brutus", "Brutus Apocalipsis", 2), new MadMaxEntry("brutus2", "Brutus Pesadilla", 2), new MadMaxEntry("brutus3", "Brutus Futurista", 2),
            new MadMaxEntry("bruiser", "Bruiser Apocalipsis", 2), new MadMaxEntry("bruiser2", "Bruiser Pesadilla", 2), new MadMaxEntry("bruiser3", "Bruiser Futurista", 2),
            new MadMaxEntry("scarab", "Scarab Apocalipsis", 2), new MadMaxEntry("scarab2", "Scarab Pesadilla", 2), new MadMaxEntry("scarab3", "Scarab Futurista", 2),
            new MadMaxEntry("monster3", "Sasquatch Apocalipsis", 2), new MadMaxEntry("monster4", "Sasquatch Futurista", 2),
        };
    }
}
