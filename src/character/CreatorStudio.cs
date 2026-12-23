using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Character
{
    /// <summary>Dónde se crea el personaje: un sitio despejado, a mediodía y con luz de frente. Al salir se deja todo como estaba.</summary>
    internal sealed class CreatorStudio
    {
        // Explanada del aeropuerto: llana, abierta y sin nada que tape.
        private static readonly Vector3 Spot = new Vector3(-1336f, -3044f, 14.9f);
        // Mirando al sur, para que el sol de mediodía dé en la cara.
        private const float Facing = 180f;
        private const int LoadMs = 3000;

        private Vector3? _from;
        private float _heading;
        private TimeSpan _time;
        private Vehicle _vehicle;
        private VehicleSeat _seat;

        public void Enter()
        {
            if (_from.HasValue) return;
            var player = Game.Player.Character;
            _vehicle = player.CurrentVehicle;
            _seat = player.SeatIndex;
            _from = player.Position;
            _heading = player.Heading;
            _time = World.CurrentTimeOfDay;
            MoveTo(player, Spot, Facing);
            Function.Call(Hash.SET_CLOCK_TIME, 12, 0, 0);
            Function.Call(Hash.SET_OVERRIDE_WEATHER, "EXTRASUNNY");
        }

        /// <summary>Cada fotograma: mantiene la orientación y añade una luz suave desde la cámara.</summary>
        public void Light(Vector3 from)
        {
            Game.Player.Character.Heading = Facing;
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, from.X, from.Y, from.Z + 0.5f, 255, 244, 230, 5f, 1.5f);
        }

        public void Leave(bool instant = false)
        {
            if (!_from.HasValue) return;
            var player = Game.Player.Character;
            Function.Call(Hash.CLEAR_OVERRIDE_WEATHER);
            Function.Call(Hash.SET_CLOCK_TIME, _time.Hours, _time.Minutes, 0);
            MoveTo(player, _from.Value, _heading, instant);
            if (_vehicle != null && _vehicle.Exists()) player.SetIntoVehicle(_vehicle, _seat);
            _vehicle = null;
            _from = null;
        }

        // El jugador queda quieto hasta que el suelo ha cargado, para que no atraviese el mapa.
        private static void MoveTo(Ped player, Vector3 at, float heading, bool instant = false)
        {
            player.IsPositionFrozen = true;
            try
            {
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
                player.PositionNoOffset = at;
                player.Heading = heading;
                int limit = Game.GameTime + LoadMs;
                while (!instant && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, player) && Game.GameTime < limit)
                    Script.Wait(0);
            }
            finally { player.IsPositionFrozen = false; }
        }
    }
}
