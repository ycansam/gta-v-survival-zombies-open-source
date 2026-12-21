using System.Collections.Generic;
using static UltimoRefugio.Bag.Clothing.GarmentTypes;

namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>
    /// Reglas por palabras clave del NOMBRE REAL (inglés) de la prenda: tipo en español y protección.
    /// Se aplican en orden y gana la primera que coincide; sin coincidencia se usa el nombre genérico del hueco.
    /// </summary>
    internal static class GarmentRules
    {
        private struct Rule
        {
            public string[] Words; public Type Type;
            public Rule(string words, Type type) { Words = words.Split('|'); Type = type; }
        }

        private static Rule R(string words, string name, Form form, int protection) => new Rule(words, T(name, form, protection));

        private static readonly Dictionary<string, Rule[]> Tables = new Dictionary<string, Rule[]>
        {
            ["p0"] = new[]
            {
                R("riot", "Casco antidisturbios", Form.Masc, 8), R("patrol helmet|police", "Casco policial", Form.Masc, 8),
                R("combat helmet|assault helmet|army helmet|military", "Casco militar", Form.Masc, 12),
                R("construction|hard hat", "Casco de obra", Form.Masc, 3), R("flight helmet", "Casco de vuelo", Form.Masc, 4),
                R("helmet", "Casco de moto", Form.Masc, 4), R("army cap", "Gorra militar", Form.Fem, 1),
                R("beanie|knit hat|winter hat", "Gorro de lana", Form.Masc, 0), R("bandana|headband|sweatband", "Bandana", Form.Fem, 0),
                R("cap|visor", "Gorra", Form.Fem, 0), R("hat|fedora|trilby|bowler|stetson|sombrero", "Sombrero", Form.Masc, 0),
            },
            ["p1"] = new[]
            {
                R("tactical goggles", "Gafas tácticas", Form.FemPl, 2), R("goggles|safety", "Gafas de protección", Form.FemPl, 1),
                R("aviator", "Gafas de aviador", Form.FemPl, 0), R("shades|sunglasses|sport|wrap", "Gafas de sol", Form.FemPl, 0),
            },
            ["p2"] = new[] { R("defender|headphone|headset|earphone|earpiece", "Auriculares", Form.MascPl, 0), R("earring|stud|hoop|plug", "Pendientes", Form.MascPl, 0) },
            ["p6"] = new[] { R("watch", "Reloj", Form.Masc, 0) },
            ["p7"] = new[] { R("bracelet|cuff|band|wrist", "Pulsera", Form.Fem, 0) },
            ["c1"] = new[]
            {
                R("ballistic", "Máscara balística", Form.Fem, 3), R("combat mask", "Máscara de combate", Form.Fem, 2),
                R("gas mask|gasp", "Máscara de gas", Form.Fem, 2), R("balaclava|ski", "Pasamontañas", Form.Masc, 1),
                R("hockey", "Máscara de hockey", Form.Fem, 1), R("bandana", "Pañuelo facial", Form.Masc, 0),
            },
            ["c2"] = new[] { R("", "Pelo", Form.Masc, 0) },
            ["c3"] = new[] { R("", "Brazos", Form.MascPl, 0) },
            ["c4"] = new[]
            {
                R("combat pants|guarded cargo|knee pad", "Pantalón militar", Form.Masc, 4), R("cargo", "Pantalón cargo", Form.Masc, 2),
                R("leather", "Pantalón de cuero", Form.Masc, 2), R("jean|denim", "Vaqueros", Form.MascPl, 0),
                R("short", "Pantalón corto", Form.Masc, 0), R("sweat|track|jogger", "Pantalón de chándal", Form.Masc, 0),
                R("overall|coverall", "Mono", Form.Masc, 1), R("chino|slack|trouser|suit", "Pantalón de vestir", Form.Masc, 0),
                R("skirt", "Falda", Form.Fem, 0), R("legging", "Mallas", Form.FemPl, 0),
            },
            ["c6"] = new[]
            {
                R("tactical boots|plated boots|uniform boots|combat boots|tech boots", "Botas tácticas", Form.FemPl, 3),
                R("work boots|road boots|raider|walking boots|flight boots|winter boots", "Botas de trabajo", Form.FemPl, 2),
                R("cowboy", "Botas vaqueras", Form.FemPl, 1), R("boot", "Botas", Form.FemPl, 1),
                R("sneaker|trainer|hi top|runner|light up|skate", "Zapatillas", Form.FemPl, 0),
                R("sandal|slider|flip", "Sandalias", Form.FemPl, 0), R("shoe|loafer|wingtip|oxford|brogue|slip", "Zapatos", Form.MascPl, 0),
            },
            ["c7"] = new[]
            {
                R("tie", "Corbata", Form.Fem, 0), R("scarf", "Bufanda", Form.Fem, 0), R("chain|pendant|necklace|link|medal|locket", "Collar", Form.Masc, 0),
                R("belt", "Cinturón", Form.Masc, 0),
            },
            ["c8"] = new[] { R("", "Camiseta interior", Form.Fem, 0) },
            ["c11"] = new[]
            {
                R("armored shirt|armor", "Camisa blindada", Form.Fem, 10),
                R("battle vest|defender vest|mercenary vest|darted vest|tactical vest|plate", "Chaleco táctico", Form.Masc, 6),
                R("combat shirt|combat top|combat sweater|tactical", "Camisa táctica", Form.Fem, 3),
                R("parka", "Parka", Form.Fem, 3), R("leather|biker", "Chaqueta de cuero", Form.Fem, 3),
                R("denim", "Chaqueta vaquera", Form.Fem, 2), R("bomber|jacket|puffer|blazer|coat|windbreaker|blouson|varsity", "Chaqueta", Form.Fem, 2),
                R("hoodie|sweatshirt|sweater|jumper|cardigan", "Sudadera", Form.Fem, 1), R("vest", "Chaleco", Form.Masc, 1),
                R("henley|long sleeve|shirt|polo|blouse", "Camisa", Form.Fem, 1), R("tee|t-shirt|tank|top|sleeveless", "Camiseta", Form.Fem, 0),
            },
        };

        /// <summary>Tipo según el nombre real de la prenda; nulo si ninguna regla lo reconoce.</summary>
        public static Type? Match(bool prop, int slot, string realName)
        {
            Rule[] rules;
            if (realName == null || !Tables.TryGetValue((prop ? "p" : "c") + slot, out rules)) return null;
            string lower = realName.ToLowerInvariant();
            foreach (var rule in rules)
                foreach (var w in rule.Words)
                    if (w.Length == 0 || lower.Contains(w)) return rule.Type;
            return null;
        }
    }
}
