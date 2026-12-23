using System.Collections.Generic;

namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>TABLA DE PROTECCIÓN: % de daño que evita cada prenda. Se cambia aquí y solo aquí.</summary>
    internal static class ProtectionTable
    {
        /// <summary>Protección total máxima (%): nunca se es invulnerable.</summary>
        public const int Cap = 75;

        public const string BodyArmor = "Chaleco antibalas";

        // Personaje propio: por tipo de prenda (lo que no figura no protege).
        private static readonly Dictionary<string, int> ByType = new Dictionary<string, int>
        {
            { BodyArmor, 40 },
            { "Camisa blindada", 18 }, { "Chaleco táctico", 15 }, { "Camisa táctica", 8 },
            { "Casco militar", 12 }, { "Casco antidisturbios", 10 }, { "Casco policial", 10 },
            { "Casco de moto", 5 }, { "Casco de vuelo", 5 }, { "Casco de obra", 3 }, { "Gorra militar", 1 },
            { "Pantalón militar", 8 }, { "Pantalón cargo", 2 }, { "Pantalón de cuero", 2 }, { "Mono", 1 },
            { "Botas tácticas", 5 }, { "Botas de trabajo", 2 }, { "Botas vaqueras", 1 }, { "Botas", 1 },
            { "Máscara balística", 4 }, { "Máscara de combate", 3 }, { "Máscara de gas", 2 },
            { "Pasamontañas", 1 }, { "Máscara de hockey", 1 },
            { "Gafas tácticas", 2 }, { "Gafas de protección", 1 },
            { "Parka", 3 }, { "Chaqueta de cuero", 3 }, { "Chaqueta vaquera", 2 }, { "Chaqueta", 2 },
            { "Sudadera", 1 }, { "Chaleco", 1 }, { "Camisa", 1 },
        };

        // Personajes de la historia: sus prendas no tienen nombre, protege según el objeto del que salieron.
        private static readonly Dictionary<string, int> ByItem = new Dictionary<string, int>
        {
            { "cloth_armor", 40 }, { "cloth_vest", 15 }, { "cloth_military", 12 }, { "cloth_police", 10 },
            { "cloth_tactical", 8 }, { "cloth_helmet", 5 }, { "cloth_boots", 2 }, { "cloth_jacket", 2 }, { "cloth_work", 2 },
        };

        public static int OfType(string name) => ByType.TryGetValue(name, out var percent) ? percent : 0;

        public static int OfItem(string id) => ByItem.TryGetValue(id, out var percent) ? percent : 0;
    }
}
