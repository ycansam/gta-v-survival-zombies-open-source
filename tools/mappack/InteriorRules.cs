using System;
using System.Collections.Generic;

namespace MapPack
{
    /// <summary>Tablas y clasificador puro de interiores (MLO): sin E/S. Orden: A nombre de arquetipo, B nombre de ymap, C mobiliario, D otro.</summary>
    internal static class InteriorRules
    {
        // (tipo, palabras). Primer acierto gana. Palabras de 3 letras o menos: token completo separado por '_'; las acabadas en '_': StartsWith.
        private static readonly (string Tipo, string[] Words)[] Table =
        {
            ("hospital", new[] { "hospital", "medical", "coroner", "morgue", "clinic" }),
            ("comisaria", new[] { "police", "sheriff", "prison", "custody" }),
            ("bomberos", new[] { "firedept", "fire_station" }),
            ("armeria", new[] { "gun", "ammu", "armoury" }),
            ("militar", new[] { "bunker", "silo", "military", "carrier", "gr_" }),
            ("gobierno", new[] { "fib", "cia", "iaa", "cityhall", "court" }),
            ("supermercado", new[] { "supermarket", "247", "conv", "liquor", "gasstation", "shop_247" }),
            ("motel", new[] { "motel", "hotel" }),
            ("bar", new[] { "bar", "club", "nightclub", "diner", "burger", "cafe", "restaurant", "clubhouse" }),
            ("oficina", new[] { "bank", "office", "ex_", "lifeinvader", "facelobby" }),
            ("taller", new[] { "modgarage", "tuner", "carmod", "chopshop", "workshop" }),
            ("garaje", new[] { "garage", "carpark" }),
            ("almacen", new[] { "warehouse", "factory", "lab", "meth", "weed", "coke", "foundry", "recycle" }),
            ("vivienda", new[] { "apa_", "apart", "house", "mansion", "trailer", "yacht", "franklin", "michael", "trevor", "lester" }),
            ("tienda", new[] { "clothes", "barber", "tattoo", "mask", "jewel", "casino" }),
            ("transito", new[] { "tunnel", "metro", "subway", "sewer", "lift", "elevator" }),
        };

        // Clases de mueble (por subcadena del modelo; primer acierto gana). "bedside" es mesa.
        private static readonly (string Clase, string[] Words)[] Furniture =
        {
            ("mesa", new[] { "bedside", "table", "desk", "counter", "worktop", "bench" }),
            ("estante", new[] { "shelf", "shelv", "rack", "bookcase" }),
            ("armario", new[] { "cabinet", "locker", "wardrobe", "drawer", "cupboard", "fridge", "safe" }),
            ("caja", new[] { "crate", "box", "pallet" }),
            ("cama", new[] { "bed" }),
            ("medico", new[] { "hosp", "medical", "gurney", "stretcher", "xray" }),
            ("taller", new[] { "toolchest", "tool_", "carlift", "engine" }),
            ("cocina", new[] { "cooker", "oven", "kitchen", "sink" }),
        };

        public static string FurnitureClass(string model)
        {
            if (string.IsNullOrEmpty(model)) return null;
            foreach (var (c, ws) in Furniture)
                foreach (var w in ws) if (model.Contains(w)) return c;
            return null;
        }

        private static bool Match(string name, string w)
        {
            if (w.EndsWith("_")) return name.StartsWith(w, StringComparison.Ordinal);
            if (w.Length <= 3) return Array.IndexOf(name.Split('_'), w) >= 0;
            return name.Contains(w);
        }

        private static string ByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var (t, ws) in Table)
                foreach (var w in ws) if (Match(name, w)) return t + ":" + w;
            return null;
        }

        /// <summary>furn: conteo de muebles por clase (puede ser null). Devuelve (tipo, regla).</summary>
        public static (string Tipo, string Regla) Classify(string arch, string ymap, IDictionary<string, int> furn)
        {
            var a = ByName(arch?.ToLowerInvariant());
            if (a != null) return (a.Substring(0, a.IndexOf(':')), "A:" + a.Substring(a.IndexOf(':') + 1));
            var b = ByName(ymap?.ToLowerInvariant());
            if (b != null) return (b.Substring(0, b.IndexOf(':')), "B:" + b.Substring(b.IndexOf(':') + 1));
            if (furn != null)
            {
                int G(string k) => furn.TryGetValue(k, out var n) ? n : 0;
                if (G("medico") >= 3) return ("hospital", "C:medico>=3");
                if (G("cama") >= 1 && G("cocina") >= 1) return ("vivienda", "C:cama+cocina");
                if (G("cama") >= 2) return ("motel", "C:cama>=2");
                if (G("taller") >= 3) return ("taller", "C:taller>=3");
                if (G("caja") + G("estante") >= 8) return ("almacen", "C:caja+estante>=8");
                if (G("mesa") >= 6) return ("oficina", "C:mesa>=6");
            }
            return ("otro", "D");
        }
    }
}
