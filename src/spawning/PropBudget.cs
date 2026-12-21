using GTA;

namespace UltimoRefugio.Spawning
{
    /// <summary>
    /// El juego tiene un tope de objetos (unos 2300 en su reserva interna): al llenarlo, crear uno más cierra el juego.
    /// Quien cree objetos de forma continua comprueba aquí que queda margen.
    /// </summary>
    internal static class PropBudget
    {
        /// <summary>Se deja de crear al llegar aquí, con margen bajo el tope del juego.</summary>
        public const int Limit = 1900;

        private static int _next, _count;

        public static int Count
        {
            get
            {
                if (Game.GameTime >= _next)
                {
                    _next = Game.GameTime + 400;
                    _count = World.GetAllProps().Length;
                }
                return _count;
            }
        }

        public static bool HasRoom => Count < Limit;

        /// <summary>Anota un objeto recién creado: la cuenta guardada sigue al día hasta el siguiente recuento real.</summary>
        public static void Added() => _count++;
    }
}
