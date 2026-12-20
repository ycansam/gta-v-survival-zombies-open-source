using GTA;

namespace UltimoRefugio.Spawning
{
    /// <summary>
    /// El único tope es el del propio juego: admite un número fijo de cuerpos y vehículos, y
    /// pasarlo lo cierra. Se deja un margen para lo que crea el juego por su cuenta.
    /// </summary>
    internal static class Pools
    {
        // Margen para lo que crea el juego, y hueco para guarniciones, tiendas y vecinos.
        private const int Spare = 21, Reserved = 45, HordeCeiling = 300, MaxVehicles = 260, RefreshMs = 250;

        // Lo que admite de verdad este juego: más si se ha ampliado con tools/nightpatch.
        // Aunque el juego admita más (450), pasar de unos 340 personajes lo congela.
        private static int MaxPeds => System.Math.Min(World.PedCapacity - Spare, 340);
        private static int MaxHorde => System.Math.Min(HordeCeiling, MaxPeds - Reserved);

        /// <summary>Un 20 % menos de infectados que el máximo que admite el juego, de día y de noche.</summary>
        public static int HordeCap => MaxHorde * 80 / 100 * (IsNight ? 70 : 100) / 100;

        /// <summary>De noche hay un 30 % menos de infectados que de día.</summary>
        private static bool IsNight { get { int h = World.CurrentTimeOfDay.Hours; return h >= 21 || h < 6; } }

        private static int _peds, _vehicles, _readAt;

        public static bool PedRoom { get { Read(); return _peds < MaxPeds; } }

        /// <summary>La horda se queda corta antes: guarniciones, tiendas y vecinos necesitan sitio.</summary>
        public static bool HordeRoom { get { Read(); return _peds < MaxHorde; } }

        public static bool VehicleRoom { get { Read(); return _vehicles < MaxVehicles; } }

        /// <summary>Se anota lo recién creado hasta la siguiente lectura.</summary>
        public static void AddPed() => _peds++;

        public static void AddVehicle() => _vehicles++;

        private static void Read()
        {
            if (Game.GameTime - _readAt < RefreshMs && _readAt <= Game.GameTime) return;
            _readAt = Game.GameTime;
            _peds = World.GetAllPeds().Length;
            _vehicles = World.GetAllVehicles().Length;
        }
    }
}
