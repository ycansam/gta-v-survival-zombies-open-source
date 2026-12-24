using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace Rodaje
{
    /// <summary>Prepara cada plano en el mundo: sitio, hora, clima, figurantes, coche y acción del personaje.</summary>
    internal sealed class Scene
    {
        private Vehicle _car;
        private Vector3 _place;
        private Ped _star;

        public void Setup(Shot shot)
        {
            Strike();
            var player = Game.Player.Character;
            if (player.IsInVehicle()) player.Task.ClearAllImmediately();
            player.Position = shot.Place;
            Script.Wait(1500);
            var street = World.GetNextPositionOnStreet(shot.Place, true);
            _place = street == Vector3.Zero || street.DistanceTo(shot.Place) > 60f ? shot.Place : street;
            player.Position = _place;
            Function.Call(Hash.SET_CLOCK_TIME, shot.Hour, 0, 0);
            Keep(shot);
        }

        /// <summary>Con el mapa ya cargado: figurantes y acción.</summary>
        public void Dress(Shot shot)
        {
            var player = Game.Player.Character;
            for (int i = 0; i < shot.Crowd; i++)
            {
                var spot = World.GetNextPositionOnSidewalk(_place.Around(5f + i % 4 * 5f));
                if (spot == Vector3.Zero || spot.DistanceTo(_place) > 45f) spot = _place.Around(6f + i % 5 * 3f);
                var ped = World.CreateRandomPed(spot);
                // Sin persistencia: así el mod lo toma como peatón y lo convierte.
                ped?.MarkAsNoLongerNeeded();
            }
            Function.Call(Hash.SET_ENTITY_VISIBLE, player, shot.Act != Act.Hidden, false);
            if (shot.Act == Act.Drive) Drive(player);
        }

        private void Drive(Ped player)
        {
            float heading = 0f;
            var node = new OutputArgument();
            var way = new OutputArgument();
            if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, _place.X, _place.Y, _place.Z, node, way, 1, 3f, 0f))
            {
                _place = node.GetResult<Vector3>();
                heading = way.GetResult<float>();
            }
            _car = World.CreateVehicle(VehicleHash.Mesa3, _place, heading);
            if (_car == null) return;
            _car.PlaceOnGround();
            player.SetIntoVehicle(_car, VehicleSeat.Driver);
            _car.IsEngineRunning = true;
            _car.AreLightsOn = true;
        }

        /// <summary>Arranca la acción justo al empezar a grabar.</summary>
        public void Action(Shot shot)
        {
            var player = Game.Player.Character;
            var ahead = player.Position + player.ForwardVector * 40f;
            switch (shot.Act)
            {
                case Act.Walk: player.Task.GoTo(ahead); break;
                case Act.Run: player.Task.RunTo(ahead); break;
                case Act.Drive:
                    if (_car != null) Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, player, _car, 14f, 786468);
                    break;
                case Act.Shoot:
                    player.Weapons.Give(WeaponHash.CarbineRifle, 300, true, true);
                    Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, player, 60f, 0);
                    break;
            }
        }

        /// <summary>Lo que hay que imponer en cada fotograma frente al mod y al juego.</summary>
        public void Keep(Shot shot)
        {
            Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
            Function.Call(Hash.THEFEED_HIDE_THIS_FRAME);
            Function.Call(Hash.DISPLAY_RADAR, false);
            Function.Call(Hash.SET_OVERRIDE_WEATHER, shot.Weather);
            Function.Call(Hash.PAUSE_CLOCK, true);
            Game.Player.WantedLevel = 0;
        }

        public Vector3 Anchor(Shot shot, out float heading)
        {
            var player = Game.Player.Character;
            heading = 0f;
            if (shot.Anchor == Rodaje.Anchor.Car && _car != null) { heading = _car.Heading; return _car.Position; }
            if (shot.Anchor == Rodaje.Anchor.Player) { heading = player.Heading; return player.Position; }
            if (shot.Anchor == Rodaje.Anchor.Infected)
            {
                // El mismo infectado durante todo el plano, salvo que muera o desaparezca.
                if (_star == null || !_star.Exists() || _star.IsDead) _star = Infected(_place).FirstOrDefault();
                if (_star != null) { heading = _star.Heading; return _star.Position; }
            }
            return _place;
        }

        private static IEnumerable<Ped> Infected(Vector3 near)
        {
            var group = World.AddRelationshipGroup("UR_INFECTADOS");
            return World.GetNearbyPeds(near, 60f)
                .Where(p => p.IsAlive && !p.IsPlayer && !p.IsRagdoll && p.RelationshipGroup == group)
                .OrderBy(p => p.Position.DistanceToSquared(near));
        }

        /// <summary>Recoge lo puesto para el plano.</summary>
        public void Strike()
        {
            _star = null;
            var player = Game.Player.Character;
            player.Task.ClearAllImmediately();
            Function.Call(Hash.SET_ENTITY_VISIBLE, player, true, false);
            _car?.Delete();
            _car = null;
        }

        public void Restore()
        {
            Strike();
            Function.Call(Hash.CLEAR_OVERRIDE_WEATHER);
            Function.Call(Hash.PAUSE_CLOCK, false);
            Function.Call(Hash.DISPLAY_RADAR, true);
        }
    }
}
