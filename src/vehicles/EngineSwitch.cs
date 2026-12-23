using System.Collections.Generic;
using GTA;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// Botón de apagar y encender el motor del vehículo que conduce el jugador. Mientras lo apagó él, un guardián lo
    /// mantiene parado (también si lo abandona) hasta que lo vuelva a encender. Sin motor encendido los infectados no lo ven.
    /// </summary>
    internal sealed class EngineSwitch
    {
        private readonly Dictionary<int, Vehicle> _off = new Dictionary<int, Vehicle>();
        private readonly List<int> _gone = new List<int>();

        /// <summary>Se llama en cada fotograma.</summary>
        public void Update(Ped player)
        {
            if (!Switches.On("boton_motor")) { _off.Clear(); return; }
            _gone.Clear();
            foreach (var pair in _off)
            {
                var car = pair.Value;
                if (car == null || !car.Exists()) { _gone.Add(pair.Key); continue; }
                if (car.IsEngineRunning) Function.Call(Hash.SET_VEHICLE_ENGINE_ON, car, false, true, true);
            }
            foreach (int handle in _gone) _off.Remove(handle);
        }

        /// <summary>Lee el botón del mando (solo en vehículo); devuelve verdadero si se pulsó.</summary>
        public bool PadPressed(Ped player) =>
            player.IsInVehicle() && Game.LastInputMethod == InputMethod.GamePad
            && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Controls.PadEngine);

        public void Toggle(Ped player, float? fuel)
        {
            if (!Switches.On("boton_motor")) return;
            var car = player.CurrentVehicle;
            if (car == null || !car.Exists() || car.Model.IsBicycle || car.Driver != player) return;
            if (_off.ContainsKey(car.Handle))
            {
                if (fuel.HasValue && fuel.Value <= 0f) { UltimoRefugio.Ui.Notices.Status("Sin gasolina", 1500); return; }
                if (!car.IsDriveable || car.EngineHealth <= VehicleCondition.MinEngine) { UltimoRefugio.Ui.Notices.Status("Motor roto", 1500); return; }
                _off.Remove(car.Handle);
                Function.Call(Hash.SET_VEHICLE_ENGINE_ON, car, true, false, true);
                UltimoRefugio.Ui.Notices.Status("Motor encendido", 1200);
            }
            else if (car.IsEngineRunning)
            {
                _off[car.Handle] = car;
                Function.Call(Hash.SET_VEHICLE_NEEDS_TO_BE_HOTWIRED, car, false);
                Function.Call(Hash.SET_VEHICLE_KEEP_ENGINE_ON_WHEN_ABANDONED, car, false);
                Function.Call(Hash.SET_VEHICLE_ENGINE_ON, car, false, true, true);
                UltimoRefugio.Ui.Notices.Status("Motor apagado", 1200);
            }
            else
            {
                // Parado por avería o sin gasolina (no por el jugador): intenta arrancarlo.
                if (fuel.HasValue && fuel.Value <= 0f) { UltimoRefugio.Ui.Notices.Status("Sin gasolina", 1500); return; }
                if (!car.IsDriveable || car.EngineHealth <= VehicleCondition.MinEngine) { UltimoRefugio.Ui.Notices.Status("Motor roto", 1500); return; }
                Function.Call(Hash.SET_VEHICLE_ENGINE_ON, car, true, false, true);
                UltimoRefugio.Ui.Notices.Status("Motor encendido", 1200);
            }
        }
    }
}
