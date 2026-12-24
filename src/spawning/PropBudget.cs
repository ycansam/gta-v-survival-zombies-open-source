using GTA;

namespace UltimoRefugio.Spawning
{
    /// <summary>
    /// El juego tiene un tope de objetos (unos 2300 en su reserva interna): al llenarlo, crear uno más cierra el juego.
    /// Quien cree objetos de forma continua comprueba aquí que queda margen.
    /// </summary>
    internal static class PropBudget
    {
        /// <summary>Se deja de crear al llegar aquí; sube solo si la reserva del juego está ampliada de verdad.</summary>
        public static int Limit => Config.CapsSettings.PropLimit(World.PropCapacity);

        private static int _next, _count;

        public static int Count
        {
            get
            {
                if (Game.GameTime >= _next)
                {
                    _next = Game.GameTime + 400;
                    _count = World.PropCount;
                }
                return _count;
            }
        }

        public static bool HasRoom => Count < Limit && Config.CapsSettings.EntitiesFit(Pools.Peds, Pools.Vehicles, Count);

        /// <summary>Anota un objeto recién creado: la cuenta guardada sigue al día hasta el siguiente recuento real.</summary>
        public static void Added() => _count++;
    }
}
