using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Vida de cada vehículo bajo los golpes: puertas, ventanillas, ruedas y motor.</summary>
    internal sealed class VehicleDamage
    {
        private const float MaxLife = 600f, ArmouredFactor = 4f, HeavyFactor = 6f;
        private const int DoorToughness = 40, Hood = 4, Trunk = 5;
        private static readonly int[] Tyres = { 0, 1, 4, 5 };

        private sealed class State
        {
            public float Taken;
            public readonly int[] Doors = new int[6];
            public int Burst;
            public bool Dead;
        }

        private readonly Dictionary<int, State> _states = new Dictionary<int, State>();

        /// <summary>Vida restante de 0 a 100.</summary>
        public float Life(Vehicle vehicle)
        {
            float engine = Math.Max(0f, Math.Min(1000f, vehicle.EngineHealth)) / 10f;
            return Math.Min(engine, 100f * Fraction(vehicle, Current(vehicle)));
        }

        /// <summary>Devuelve a un vehículo guardado el desgaste que tenía.</summary>
        public void Restore(Vehicle vehicle, float life)
        {
            if (life >= 100f) return;
            var state = _states[vehicle.Handle] = new State();
            state.Taken = Max(vehicle) * (1f - life / 100f);
            vehicle.BodyHealth = Math.Max(100f, life * 10f);
            Apply(vehicle, state, vehicle.Position);
        }

        public void Reset(Vehicle vehicle)
        {
            _states.Remove(vehicle.Handle);
            vehicle.IsDriveable = true;
        }

        /// <summary>Blindaje (0-100) del vehículo en propiedad; lo fija quien lo guarda. A 100 no recibe daño; por debajo, proporcionalmente menos.</summary>
        public Func<Vehicle, int> ArmorOf { get; set; }

        /// <summary>Momento (GameTime) del último golpe de infectado aplicado, para que el blindaje parcial no lo descuente dos veces.</summary>
        public int LastHitAt { get; private set; }

        public void Hit(Vehicle vehicle, Vector3 attacker, Ped occupant, int damage)
        {
            if (Convoys.ConvoyBody.IsArmored(vehicle)) return;
            int armor = ArmorOf == null ? 0 : ArmorOf(vehicle);
            if (armor >= 100) return;
            if (armor > 0)
            {
                damage = damage * (100 - armor) / 100;
                LastHitAt = Game.GameTime;
                if (damage <= 0) return;
            }
            var local = vehicle.GetPositionOffset(attacker);
            var state = Current(vehicle);
            if (state == null) _states[vehicle.Handle] = state = new State();
            state.Taken += damage;

            // Abolladura en el lado desde el que golpean.
            // Solo el lado golpeado (radio pequeño) y en proporción a lo que va perdiendo de vida.
            Function.Call(Hash.SET_VEHICLE_DAMAGE, vehicle, local.X * 0.8f, local.Y * 0.8f, local.Z + 0.3f,
                damage * 30f / Hardness(vehicle), 45f, true);
            vehicle.DirtLevel = Math.Min(15f, vehicle.DirtLevel + 0.6f);
            // La carrocería baja a la par que la vida: con la mitad de vida, la mitad del estado.
            vehicle.BodyHealth = Math.Min(vehicle.BodyHealth, 100f + 900f * Fraction(vehicle, state));

            BatterDoor(vehicle, state, local, occupant, damage);
            Apply(vehicle, state, attacker);
            Reach(vehicle, local, occupant, damage);
        }

        // Reparado en un taller del juego: vuelve entero y se olvida el desgaste.
        private State Current(Vehicle vehicle)
        {
            if (!_states.TryGetValue(vehicle.Handle, out var state)) return null;
            if (vehicle.EngineHealth < 999f || vehicle.BodyHealth < 999f) return state;
            Reset(vehicle);
            return null;
        }

        private static float Max(Vehicle vehicle) =>
            MaxLife * Hardness(vehicle);

        // Un camión de carga aguanta mucho más que un coche: los infectados lo abollan pero no lo paran.
        /// <summary>Vehículos a los que el mecánico ha puesto blindaje en esta sesión.</summary>
        public static readonly System.Collections.Generic.HashSet<int> Reinforced = new System.Collections.Generic.HashSet<int>();

        private static float Hardness(Vehicle vehicle) =>
            Reinforced.Contains(vehicle.Handle) ? ArmouredFactor
            : vehicle.ClassType == VehicleClass.Military ? ArmouredFactor
            : vehicle.ClassType == VehicleClass.Industrial || vehicle.ClassType == VehicleClass.Commercial ? HeavyFactor : 1f;

        private static float Fraction(Vehicle vehicle, State state) =>
            state == null ? 1f : Math.Max(0f, 1f - state.Taken / Max(vehicle));

        private static void BatterDoor(Vehicle vehicle, State state, Vector3 local, Ped occupant, int damage)
        {
            int door = DoorAt(vehicle, local);
            if (!HasDoor(vehicle, door) || Broken(vehicle, door)) return;
            state.Doors[door] += damage;
            // Una ventanilla solo se rompe en la puerta golpeada, cuando ya ha aguantado la mitad de su aguante.
            if (state.Doors[door] >= DoorToughness * (Max(vehicle) / MaxLife) / 2 && Spawn.Next(0, 100) < 10 && door < Hood)
                Function.Call(Hash.SMASH_VEHICLE_WINDOW, vehicle, door);
            if (state.Doors[door] < DoorToughness * (Max(vehicle) / MaxLife)) return;
            Function.Call(Hash.SET_VEHICLE_DOOR_BROKEN, vehicle, door, false);
            if (occupant.Handle == Game.Player.Character.Handle && door == (int)occupant.SeatIndex + 1)
                UltimoRefugio.Ui.Notices.Warn("~r~¡Te han arrancado la puerta!");
        }

        private static void Apply(Vehicle vehicle, State state, Vector3 attacker)
        {
            float left = Fraction(vehicle, state);
            vehicle.EngineHealth = Math.Min(vehicle.EngineHealth, left * 1000f);

            int flat = Math.Min(Tyres.Length, (int)((1f - left) * 5f));
            var local = vehicle.GetPositionOffset(attacker);
            // Primero la rueda del lado y extremo que están golpeando.
            int near = (local.Y < 0 ? 2 : 0) + (local.X > 0 ? 1 : 0);
            for (; state.Burst < flat; state.Burst++)
                Function.Call(Hash.SET_VEHICLE_TYRE_BURST, vehicle, Tyres[(near + state.Burst) % Tyres.Length], false, 1000f);

            if (left > 0f || state.Dead) return;
            state.Dead = true;
            vehicle.IsEngineRunning = false;
            vehicle.IsDriveable = false;
            if (Game.Player.Character.CurrentVehicle == vehicle) UltimoRefugio.Ui.Notices.Warn("~r~El vehículo ya no funciona.");
        }

        // El ocupante solo está expuesto por el hueco de su puerta o su ventanilla.
        private static void Reach(Vehicle vehicle, Vector3 local, Ped occupant, int damage)
        {
            var type = vehicle.ClassType;
            if (type == VehicleClass.Motorcycles || type == VehicleClass.Cycles)
            {
                occupant.ApplyDamage(damage);
                return;
            }
            // En la torreta va al descubierto: le alcanzan desde cualquier lado.
            if (Function.Call<bool>(Hash.IS_TURRET_SEAT, vehicle, (int)occupant.SeatIndex))
            {
                occupant.ApplyDamage(damage);
                return;
            }
            int door = (int)occupant.SeatIndex + 1;
            if (door < 0 || door > 3 || DoorAt(vehicle, local) != door) return;
            if (Broken(vehicle, door)) occupant.ApplyDamage(damage);
            else if (!Function.Call<bool>(Hash.IS_VEHICLE_WINDOW_INTACT, vehicle, door))
                occupant.ApplyDamage(Math.Max(1, damage / 3));
        }

        // 0 delantera izquierda, 1 delantera derecha, 2 y 3 traseras, 4 capó, 5 maletero.
        private static int DoorAt(Vehicle vehicle, Vector3 local)
        {
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, vehicle.Model.Hash, min, max);
            float length = max.GetResult<Vector3>().Y;
            if (local.Y > length * 0.75f) return Hood;
            if (local.Y < -length * 0.75f) return Trunk;
            int side = local.X > 0 ? 1 : 0;
            return local.Y < -0.2f && HasDoor(vehicle, side + 2) ? side + 2 : side;
        }

        private static bool HasDoor(Vehicle vehicle, int door) =>
            Function.Call<bool>(Hash.GET_IS_DOOR_VALID, vehicle, door);

        private static bool Broken(Vehicle vehicle, int door) =>
            HasDoor(vehicle, door) && Function.Call<bool>(Hash.IS_VEHICLE_DOOR_DAMAGED, vehicle, door);
    }
}
