using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// Faros en ciclo: apagadas, cortas, largas. Los dibuja el mod, así que alumbran aunque el coche
    /// esté destrozado o sin motor.
    /// </summary>
    internal sealed class Headlights
    {
        private const float Visible = 150f;
        // Largas suaves: poco brillo y radio y alcance medios, para que no deslumbren ni dejen destellos en el suelo y las superficies.
        private const float HighDistance = 60f, HighBrightness = 7f, HighRadius = 11f, LowDistance = 18f, LowBrightness = 5f, BeamGlow = 0.6f;
        private const int HoldEngineMs = 700;
        private int _pressedAt;
        private bool _held;
        // 1 cortas, 2 largas; sin entrada, apagadas.
        private readonly Dictionary<int, (Vehicle Car, int Mode)> _on = new Dictionary<int, (Vehicle, int)>();

        public void Toggle(Ped player)
        {
            var vehicle = player.CurrentVehicle;
            if (vehicle == null) return;
            int mode = _on.TryGetValue(vehicle.Handle, out var lamp) ? (lamp.Mode + 1) % 3 : 1;
            if (mode == 0)
            {
                _on.Remove(vehicle.Handle);
                Set(vehicle, 1, false);
            }
            else _on[vehicle.Handle] = (vehicle, mode);
            UltimoRefugio.Ui.Notices.Status(mode == 0 ? "Luces apagadas" : mode == 1 ? "Luces cortas" : "Luces largas", 1200);
        }

        /// <summary>Se llama en cada fotograma.</summary>
        public void Update(Ped player, System.Action<Ped> onHold = null, bool readInput = true)
        {
            if (player.IsInVehicle())
            {
                // Se lee aquí para que el juego no cambie las luces por su cuenta.
                Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, (int)Controls.PadHeadlights, true);
                if (!readInput) _pressedAt = 0;
                else if (!Function.Call<bool>(Hash.IS_USING_KEYBOARD_AND_MOUSE, 2)) ReadPad(player, onHold);
            }
            else _pressedAt = 0;
            foreach (var pair in _on.ToList())
            {
                var (car, mode) = pair.Value;
                if (!car.Exists()) _on.Remove(pair.Key);
                else if (car.Position.DistanceTo(player.Position) < Visible) Shine(car, mode == 2);
            }
        }

        /// <summary>Con mando: toque corto = luces; mantener la cruceta de las luces = apagar o encender el motor.</summary>
        private void ReadPad(Ped player, System.Action<Ped> onHold)
        {
            int pad = (int)Controls.PadHeadlights;
            if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, pad)) { _pressedAt = Game.GameTime; _held = false; }
            if (_pressedAt == 0) return;
            if (!_held && onHold != null && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, pad) && Game.GameTime - _pressedAt >= HoldEngineMs)
            {
                _held = true;
                onHold(player);
            }
            if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 0, pad))
            {
                if (!_held && (onHold == null || Game.GameTime - _pressedAt < HoldEngineMs)) Toggle(player);
                _pressedAt = 0;
            }
        }

        private static void Set(Vehicle vehicle, int lights, bool full)
        {
            Function.Call(Hash.SET_VEHICLE_LIGHTS, vehicle, lights);
            Function.Call(Hash.SET_VEHICLE_FULLBEAM, vehicle, full);
        }

        private static void Shine(Vehicle vehicle, bool high)
        {
            Set(vehicle, 2, high);
            // El juego dibuja además su propio halo de faros: se atenúa en las largas.
            Function.Call(Hash.SET_VEHICLE_LIGHT_MULTIPLIER, vehicle, high ? BeamGlow : 1f);
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, vehicle.Model.Hash, min, max);
            var size = max.GetResult<Vector3>();
            var ahead = vehicle.ForwardVector;
            // Las cortas miran al suelo; las largas, al frente y mucho más lejos.
            var beam = ahead - new Vector3(0f, 0f, high ? 0.02f : 0.22f);
            foreach (float side in new[] { -0.6f, 0.6f })
            {
                var from = vehicle.Position + ahead * (size.Y + 0.1f) + vehicle.RightVector * (size.X * side);
                Function.Call(Hash.DRAW_SPOT_LIGHT, from.X, from.Y, from.Z, beam.X, beam.Y, beam.Z,
                    255, 240, 210, high ? HighDistance : LowDistance, high ? HighBrightness : LowBrightness, 0f, high ? HighRadius : 26f, 1f);
            }
        }
    }
}
