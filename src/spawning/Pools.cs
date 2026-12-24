using GTA;
using Caps = UltimoRefugio.Config.CapsSettings;

namespace UltimoRefugio.Spawning
{
    /// <summary>
    /// El único tope es el del propio juego: admite un número fijo de cuerpos y vehículos, y
    /// pasarlo lo cierra. Se deja un margen para lo que crea el juego por su cuenta.
    /// </summary>
    internal static class Pools
    {
        // Vehículos: el juego deja de crear hacia 128-131; el decorado se queda antes para dejar sitio a lo que importa.
        // Margen para lo que crea el juego, y hueco para guarniciones, tiendas y vecinos.
        private const int Spare = 21, Reserved = 45, RefreshMs = 250;
        private static int HordeCeiling => Caps.Get("horda_tope");
        private static int MaxVehicles => Caps.Get("vehiculos_max");
        private static int SceneryVehicles => Caps.Get("vehiculos_escenario");

        // Lo que admite de verdad este juego: más si se ha ampliado con tools/nightpatch.
        // Aunque el juego admita más (450), pasar de unos 340 personajes lo congela.
        // En los cierres del juego con volcado, la cuenta de personajes estaba siempre entre 239 y 256 y nunca pasó de 256:
        // hay una reserva del juego que se llena antes que la que informa PedCapacity. Tope duro con margen para lo que crea el juego.
        private static int HardPeds => Caps.Get("peds_duro");
        private static int MaxPeds => System.Math.Min(System.Math.Min(World.PedCapacity - Spare, 340), HardPeds);
        private static int MaxHorde => System.Math.Min(HordeCeiling, MaxPeds - Reserved);

        /// <summary>Un 20 % menos de infectados que el máximo que admite el juego, de día y de noche.</summary>
        public static int HordeCap => Config.DensitySettings.Increased(
            Config.DensitySettings.Reduced(MaxHorde * 80 / 100 * (IsNight ? 88 : 100) / 100));

        /// <summary>De noche el tope de la horda es un 12 % menor que de día (antes 30 %; sube junto al +25 % de cupo nocturno).</summary>
        private static bool IsNight { get { int h = World.CurrentTimeOfDay.Hours; return h >= 21 || h < 6; } }

        private static int _peds, _vehicles, _readAt;

        /// <summary>Máximo de personajes vivos visto en esta partida, para el registro de cierres.</summary>
        public static int PeakPeds { get; private set; }

        public static bool PedRoom { get { Read(); return _peds < MaxPeds && Caps.EntitiesFit(_peds, _vehicles, PropBudget.Count); } }

        /// <summary>La horda se queda corta antes: guarniciones, tiendas y vecinos necesitan sitio.</summary>
        public static bool HordeRoom { get { Read(); return _peds < MaxHorde; } }

        public static int Peds { get { Read(); return _peds; } }

        public static int Vehicles { get { Read(); return _vehicles; } }

        public static bool VehicleRoom { get { Read(); return _vehicles < MaxVehicles; } }

        public static bool SceneryVehicleRoom { get { Read(); return _vehicles < SceneryVehicles; } }

        /// <summary>Se anota lo recién creado hasta la siguiente lectura.</summary>
        public static void AddPed() => _peds++;

        public static void AddVehicle() => _vehicles++;

        private static void Read()
        {
            if (Game.GameTime - _readAt < RefreshMs && _readAt <= Game.GameTime) return;
            _readAt = Game.GameTime;
            // Contar sin enumerar: cada entidad enumerada gasta un handle de script.
            _peds = World.PedCount;
            _vehicles = World.VehicleCount;
            if (_peds > PeakPeds) PeakPeds = _peds;
        }
    }
}
