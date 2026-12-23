using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Memory;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Reparación del motor a pie: capó abierto, animación de mecánico y, al terminar, se gastan las piezas.</summary>
    internal sealed class EngineRepair : Actions.ILongAction
    {
        private const string Dict = "mini@repair";
        private static readonly string[] Clips = { "fixing_a_player", "fixing_a_ped" };
        private static readonly int[] Wheels = { 0, 1, 4, 5 };
        private const int CancelControl = 177;

        private readonly Inventory _inventory;
        private readonly VehicleDamage _damage;
        private readonly ParkedCars _parked;
        private Vehicle _vehicle;
        private RepairNeeds _needs;
        private readonly List<int> _burst = new List<int>();
        private Vector3 _vehicleAt, _playerAt;
        private int _door, _health, _startedAt, _endAt, _animDeadline, _checkAt, _clip;
        private bool _animStarted, _animChecked;

        public EngineRepair(Inventory inventory, VehicleDamage damage, ParkedCars parked)
        {
            _inventory = inventory;
            _damage = damage;
            _parked = parked;
        }

        public bool Working { get; private set; }

        /// <summary>Avance de 0 a 1 mientras se repara.</summary>
        public float Progress => !Working ? 0f : Math.Max(0f, Math.Min(1f, (Game.GameTime - _startedAt) / (float)Math.Max(1, _endAt - _startedAt)));

        /// <summary>Ruedas reventadas ahora mismo (0, 1, 4 y 5 son las de un coche).</summary>
        public static List<int> BurstWheels(Vehicle vehicle) =>
            Wheels.Where(w => Function.Call<bool>(Hash.IS_VEHICLE_TYRE_BURST, vehicle, w, false)).ToList();

        public bool CanPay(RepairNeeds needs) =>
            needs.Parts.All(p => _inventory.Slots.Count(p.Id) >= p.Count);

        public void Begin(Ped player, Vehicle vehicle, Vector3 anchor, float engineSign, RepairNeeds needs)
        {
            UltimoRefugio.Diagnostics.Breadcrumb.Step("coche: empezar reparacion del motor");
            _vehicle = vehicle;
            _needs = needs;
            _burst.Clear();
            _burst.AddRange(BurstWheels(vehicle));
            _vehicleAt = vehicle.Position;
            _playerAt = player.Position;
            _health = player.Health;
            _door = engineSign > 0f ? 4 : 5;
            _startedAt = Game.GameTime;
            _endAt = _startedAt + needs.Seconds * 1000;
            _animDeadline = _startedAt + 1000;
            _animStarted = _animChecked = false;
            _clip = 0;
            Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, vehicle, _door, false, false);
            player.Heading = (float)(Math.Atan2(-(anchor.X - player.Position.X), anchor.Y - player.Position.Y) * 180.0 / Math.PI);
            Function.Call(Hash.REQUEST_ANIM_DICT, Dict);
            Working = true;
        }

        public void Cancel(Ped player, string reason = null)
        {
            if (!Working) return;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("coche: reparacion cancelada");
            Stop(player);
            if (reason != null) Ui.Notices.Warn(reason);
        }

        public void Abort() => Cancel(Game.Player.Character);

        public void Update(Ped player)
        {
            if (!Working) return;
            if (_vehicle == null || !_vehicle.Exists()) { Cancel(player, "El vehículo ha desaparecido."); return; }
            if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, CancelControl)) { Cancel(player, "Reparación cancelada."); return; }
            if (player.IsInVehicle()) { Cancel(player); return; }
            if (player.Health < _health) { Cancel(player, "Te han herido: dejas la reparación."); return; }
            if (player.IsRagdoll) { Cancel(player); return; }
            if (_vehicle.Position.DistanceTo(_vehicleAt) > 0.5f) { Cancel(player, "El vehículo se ha movido."); return; }
            if (player.Position.DistanceTo(_playerAt) > 2.5f) { Cancel(player, "Te has alejado del motor."); return; }
            PlayAnimation(player);
            if (Game.GameTime >= _endAt) Finish(player);
            else Ui.ActionBar.Draw("Reparando el motor", (_endAt - Game.GameTime) / 1000f, Progress);
        }

        private void PlayAnimation(Ped player)
        {
            if (!_animStarted)
            {
                if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, Dict)) StartClip(player);
                else if (Game.GameTime >= _animDeadline) _animStarted = _animChecked = true;
                return;
            }
            // Si el primer clip no suena, se prueba el otro una vez.
            if (_animChecked || Game.GameTime < _checkAt) return;
            if (!Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, player, Dict, Clips[_clip], 3) && _clip == 0)
            {
                _clip = 1;
                StartClip(player);
                return;
            }
            _animChecked = true;
        }

        private void StartClip(Ped player)
        {
            Function.Call(Hash.TASK_PLAY_ANIM, player, Dict, Clips[_clip], 8f, -8f, -1, 1, 0f, false, false, false);
            _animStarted = true;
            _checkAt = Game.GameTime + 400;
            _animChecked = _clip == 1;
        }

        private void Finish(Ped player)
        {
            // Las piezas se vuelven a comprobar: pudieron tirarse mientras se trabajaba.
            if (!CanPay(_needs)) { Cancel(player, "Te faltan piezas."); return; }
            UltimoRefugio.Diagnostics.Breadcrumb.Step("coche: gastar piezas y reparar el motor");
            foreach (var part in _needs.Parts.Where(p => p.Spent)) _inventory.Slots.Remove(part.Id, part.Count);
            var vehicle = _vehicle;
            vehicle.EngineHealth = 1000f;
            vehicle.IsDriveable = true;
            _damage.Reset(vehicle);
            foreach (int wheel in _burst) Function.Call(Hash.SET_VEHICLE_TYRE_FIXED, vehicle, wheel);
            _parked.Keep(vehicle);
            Stop(player);
            Ui.Notices.Good("Motor reparado.");
        }

        private void Stop(Ped player)
        {
            Working = false;
            if (_animStarted) player.Task.ClearAnimation(Dict, Clips[_clip]);
            Function.Call(Hash.REMOVE_ANIM_DICT, Dict);
            if (_vehicle != null && _vehicle.Exists()) Function.Call(Hash.SET_VEHICLE_DOOR_SHUT, _vehicle, _door, false);
            _vehicle = null;
        }
    }
}
