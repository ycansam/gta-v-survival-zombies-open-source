using GTA;
using GTA.Native;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Si los infectados ven y pueden atacar al jugador cuando va dentro de un vehículo: con el motor apagado no lo ven por dentro;
    /// con el motor encendido y los cristales tintados lo persiguen y rondan el coche, pero no lo golpean. Solo el jugador.
    /// </summary>
    internal static class VehicleConcealment
    {
        /// <summary>Alcance de visión con el motor apagado y algún cristal roto (se entrevé el interior).</summary>
        public const float BrokenSight = 8f;
        private const int GlassCheckMs = 500;
        private static int _glassCar, _glassAt;
        private static bool _glassBroken;

        /// <summary>Motor apagado y cristales sanos: no se le detecta por vista ni ruido y no es presa.</summary>
        public static bool Unseen(Ped ped) => Inside(ped, out var car) && !car.IsEngineRunning && !GlassBroken(car);

        /// <summary>Igual, pero un infectado alertado sabe que hay alguien dentro.</summary>
        public static bool Unseen(Ped ped, int infectedId) => Unseen(ped) && !Alerted(infectedId);

        /// <summary>Alcance máximo de visión por el estado del vehículo (motor apagado y cristal roto: corto).</summary>
        public static float SightCap(Ped ped) =>
            Inside(ped, out var car) && !car.IsEngineRunning && GlassBroken(car) ? BrokenSight : float.MaxValue;

        /// <summary>Hay algo que oculta o protege al jugador (motor apagado o tinte).</summary>
        public static bool Protective(Ped ped) => Inside(ped, out var car) && (!car.IsEngineRunning || TintLevel(car) > 0);

        /// <summary>Motor encendido y cristales tintados: este infectado concreto no ve lo bastante bien para golpear (por nivel de tinte).</summary>
        public static bool Shielded(Ped ped, int infectedId) =>
            Inside(ped, out var car) && car.IsEngineRunning && TintLevel(car) > 0 && !Hits(TintLevel(car), infectedId)
            && !GlassBroken(car) && !Alerted(infectedId);

        /// <summary>Si pueden golpearlo (a él o a su coche).</summary>
        public static bool Attackable(Ped ped, int infectedId) =>
            (Inside(ped, out _) && Alerted(infectedId)) || (!Unseen(ped) && !Shielded(ped, infectedId));

        private static bool Alerted(int infectedId) => AlertedSet.Is(infectedId);

        /// <summary>Alguna ventanilla (0-7) rota; se comprueba cada medio segundo.</summary>
        private static bool GlassBroken(Vehicle car)
        {
            if (!Diagnostics.Switches.On("infectados_alertados")) return false;
            int now = Game.GameTime;
            if (car.Handle == _glassCar && now - _glassAt < GlassCheckMs) return _glassBroken;
            bool broken = false;
            for (int i = 0; i < 8 && !broken; i++) broken = !Function.Call<bool>(Hash.IS_VEHICLE_WINDOW_INTACT, car, i);
            if (broken && !(car.Handle == _glassCar && _glassBroken) && car.IsEngineRunning && TintLevel(car) > 0)
                Diagnostics.Breadcrumb.Step($"cristales rotos en coche {car.Handle}: el tinte ya no protege");
            _glassCar = car.Handle;
            _glassAt = now;
            _glassBroken = broken;
            return broken;
        }

        /// <summary>Nivel de tinte 0..3 (0 sin tinte, 3 negro total).</summary>
        private static int TintLevel(Vehicle car)
        {
            int native = Function.Call<int>(Hash.GET_VEHICLE_WINDOW_TINT, car);
            var map = UltimoRefugio.Config.VehicleUpgradeSettings.TintNative;
            for (int level = 1; level < map.Length; level++) if (map[level] == native) return level;
            return 0;
        }

        /// <summary>Cada infectado tiene un valor fijo 0..99: golpea si el porcentaje del nivel lo supera (a más tinte, menos golpean; 0 % al máximo).</summary>
        private static bool Hits(int level, int infectedId) =>
            (uint)(infectedId * 2654435761u) % 100u < UltimoRefugio.Config.VehicleUpgradeSettings.TintHitPercent[level];

        private static bool Inside(Ped ped, out Vehicle car)
        {
            car = null;
            if (ped == null || !ped.Exists() || ped.Handle != Game.Player.Character.Handle || !ped.IsInVehicle()) return false;
            car = ped.CurrentVehicle;
            return car != null && car.Exists();
        }
    }
}
