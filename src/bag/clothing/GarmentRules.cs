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

        private static Rule R(string words, string name, Form form) => new Rule(words, T(name, form, ProtectionTable.OfType(name)));

        private static readonly Dictionary<string, Rule[]> Tables = new Dictionary<string, Rule[]>
        {
            ["p0"] = new[]
            {
                R("riot", "Casco antidisturbios", Form.Masc), R("patrol helmet|police", "Casco policial", Form.Masc),
                R("combat helmet|assault helmet|army helmet|military", "Casco militar", Form.Masc),
                R("construction|hard hat", "Casco de obra", Form.Masc), R("flight helmet", "Casco de vuelo", Form.Masc),
                R("helmet", "Casco de moto", Form.Masc), R("army cap", "Gorra militar", Form.Fem),
                R("beanie|knit hat|winter hat", "Gorro de lana", Form.Masc), R("bandana|headband|sweatband", "Bandana", Form.Fem),
                R("cap|visor", "Gorra", Form.Fem), R("hat|fedora|trilby|bowler|stetson|sombrero", "Sombrero", Form.Masc),
            },
            ["p1"] = new[]
            {
                R("tactical goggles", "Gafas tácticas", Form.FemPl), R("goggles|safety", "Gafas de protección", Form.FemPl),
                R("aviator", "Gafas de aviador", Form.FemPl), R("shades|sunglasses|sport|wrap", "Gafas de sol", Form.FemPl),
            },
            ["p2"] = new[] { R("defender|headphone|headset|earphone|earpiece", "Auriculares", Form.MascPl), R("earring|stud|hoop|plug", "Pendientes", Form.MascPl) },
            ["p6"] = new[] { R("watch", "Reloj", Form.Masc) },
            ["p7"] = new[] { R("bracelet|cuff|band|wrist", "Pulsera", Form.Fem) },
            ["c1"] = new[]
            {
                R("ballistic", "Máscara balística", Form.Fem), R("combat mask", "Máscara de combate", Form.Fem),
                R("gas mask|gasp", "Máscara de gas", Form.Fem), R("balaclava|ski", "Pasamontañas", Form.Masc),
                R("hockey", "Máscara de hockey", Form.Fem), R("bandana", "Pañuelo facial", Form.Masc),
            },
            ["c2"] = new[] { R("", "Pelo", Form.Masc) },
            ["c3"] = new[] { R("", "Brazos", Form.MascPl) },
            ["c4"] = new[]
            {
                R("combat pants|guarded cargo|knee pad", "Pantalón militar", Form.Masc), R("cargo", "Pantalón cargo", Form.Masc),
                R("leather", "Pantalón de cuero", Form.Masc), R("jean|denim", "Vaqueros", Form.MascPl),
                R("short", "Pantalón corto", Form.Masc), R("sweat|track|jogger", "Pantalón de chándal", Form.Masc),
                R("overall|coverall", "Mono", Form.Masc), R("chino|slack|trouser|suit", "Pantalón de vestir", Form.Masc),
                R("skirt", "Falda", Form.Fem), R("legging", "Mallas", Form.FemPl),
            },
            ["c6"] = new[]
            {
                R("tactical boots|plated boots|uniform boots|combat boots|tech boots", "Botas tácticas", Form.FemPl),
                R("work boots|road boots|raider|walking boots|flight boots|winter boots", "Botas de trabajo", Form.FemPl),
                R("cowboy", "Botas vaqueras", Form.FemPl), R("boot", "Botas", Form.FemPl),
                R("sneaker|trainer|hi top|runner|light up|skate", "Zapatillas", Form.FemPl),
                R("sandal|slider|flip", "Sandalias", Form.FemPl), R("shoe|loafer|wingtip|oxford|brogue|slip", "Zapatos", Form.MascPl),
            },
            ["c7"] = new[]
            {
                R("tie", "Corbata", Form.Fem), R("scarf", "Bufanda", Form.Fem), R("chain|pendant|necklace|link|medal|locket", "Collar", Form.Masc),
                R("belt", "Cinturón", Form.Masc),
            },
            ["c8"] = new[] { R("", "Camiseta interior", Form.Fem) },
            ["c11"] = new[]
            {
                R("armored shirt|armor", "Camisa blindada", Form.Fem),
                R("battle vest|defender vest|mercenary vest|darted vest|tactical vest|plate", "Chaleco táctico", Form.Masc),
                R("combat shirt|combat top|combat sweater|tactical", "Camisa táctica", Form.Fem),
                R("parka", "Parka", Form.Fem), R("leather|biker", "Chaqueta de cuero", Form.Fem),
                R("denim", "Chaqueta vaquera", Form.Fem), R("bomber|jacket|puffer|blazer|coat|windbreaker|blouson|varsity", "Chaqueta", Form.Fem),
                R("hoodie|sweatshirt|sweater|jumper|cardigan", "Sudadera", Form.Fem), R("vest", "Chaleco", Form.Masc),
                R("henley|long sleeve|shirt|polo|blouse", "Camisa", Form.Fem), R("tee|t-shirt|tank|top|sleeveless", "Camiseta", Form.Fem),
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
