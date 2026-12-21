namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>Color en español (concordado con el tipo) sacado del nombre real inglés de la prenda.</summary>
    internal static class GarmentColors
    {
        // palabra inglesa, masculino, femenino, masculino plural, femenino plural
        private static readonly string[][] Table =
        {
            new[] { "black", "negro", "negra", "negros", "negras" }, new[] { "white", "blanco", "blanca", "blancos", "blancas" },
            new[] { "gray", "gris", "gris", "grises", "grises" }, new[] { "grey", "gris", "gris", "grises", "grises" },
            new[] { "blue", "azul", "azul", "azules", "azules" }, new[] { "red", "rojo", "roja", "rojos", "rojas" },
            new[] { "green", "verde", "verde", "verdes", "verdes" }, new[] { "brown", "marrón", "marrón", "marrones", "marrones" },
            new[] { "beige", "beige", "beige", "beiges", "beiges" }, new[] { "yellow", "amarillo", "amarilla", "amarillos", "amarillas" },
            new[] { "navy", "azul marino", "azul marino", "azul marino", "azul marino" }, new[] { "khaki", "caqui", "caqui", "caqui", "caqui" },
            new[] { "tan", "caqui", "caqui", "caqui", "caqui" }, new[] { "orange", "naranja", "naranja", "naranjas", "naranjas" },
            new[] { "purple", "morado", "morada", "morados", "moradas" }, new[] { "pink", "rosa", "rosa", "rosas", "rosas" },
            new[] { "olive", "oliva", "oliva", "oliva", "oliva" }, new[] { "teal", "turquesa", "turquesa", "turquesa", "turquesa" },
        };

        /// <summary>Complemento de color del nombre real (p. ej. «negra», «de camuflaje»); vacío si no hay.</summary>
        public static string Of(string realName, GarmentTypes.Form form)
        {
            if (realName == null) return "";
            string lower = " " + realName.ToLowerInvariant().Replace('-', ' ') + " ";
            if (lower.Contains(" camo ") || lower.Contains(" digital ") || lower.Contains(" woodland ") || lower.Contains(" splinter ")) return "de camuflaje";
            foreach (var c in Table)
                if (lower.Contains(" " + c[0] + " ")) return c[1 + (int)form];
            return "";
        }
    }
}
