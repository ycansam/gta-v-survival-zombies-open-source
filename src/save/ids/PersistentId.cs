using System;

namespace UltimoRefugio.Saves
{
    /// <summary>
    /// Identificador propio de lo que se guarda: no depende del número que el juego da a la entidad ni del reloj de la
    /// sesión. En el texto de una entrada va al final, tras «#»; las entradas antiguas no lo traen.
    /// </summary>
    internal static class PersistentId
    {
        private const char Mark = '#';

        public static string New(char kind) => kind + Guid.NewGuid().ToString("N").Substring(0, 12);

        public static string Tag(string entry, string id) => entry + Mark + id;

        /// <summary>Quita el id de la entrada; sin id guardado devuelve uno nuevo.</summary>
        public static string Untag(ref string entry, char kind)
        {
            int cut = entry.LastIndexOf(Mark);
            if (cut < 0) return New(kind);
            string id = entry.Substring(cut + 1);
            entry = entry.Substring(0, cut);
            return id;
        }
    }
}
