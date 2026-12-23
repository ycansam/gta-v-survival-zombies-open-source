using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Trabajo propio de blindaje junto al coche: animación de mecánico, barra de progreso y, al acabar, un callback que cobra y sube el nivel.</summary>
    internal sealed class ArmorWork : Actions.ILongAction
    {
        private const string Dict = "mini@repair", Clip = "fixing_a_player";
        private const int CancelControl = 177;

        private Vehicle _vehicle;
        private Vector3 _playerAt;
        private int _startedAt, _endAt, _health;
        private bool _animStarted;
        private Func<bool> _finish;

        public bool Working { get; private set; }

        /// <param name="finish">Se llama al terminar; cobra los materiales y sube el nivel. Falso si ya no se puede pagar.</param>
        public void Begin(Ped player, Vehicle vehicle, int seconds, Func<bool> finish)
        {
            _vehicle = vehicle;
            _finish = finish;
            _playerAt = player.Position;
            _health = player.Health;
            _startedAt = Game.GameTime;
            _endAt = _startedAt + seconds * 1000;
            _animStarted = false;
            var at = vehicle.Position;
            player.Heading = (float)(Math.Atan2(-(at.X - player.Position.X), at.Y - player.Position.Y) * 180.0 / Math.PI);
            Function.Call(Hash.REQUEST_ANIM_DICT, Dict);
            Working = true;
        }

        public void Abort()
        {
            if (Working) Stop(Game.Player.Character, null);
        }

        public void Update(Ped player)
        {
            if (!Working) return;
            if (_vehicle == null || !_vehicle.Exists()) { Stop(player, "El vehículo ha desaparecido."); return; }
            if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, CancelControl)) { Stop(player, "Blindaje cancelado."); return; }
            if (player.IsInVehicle() || player.IsRagdoll) { Stop(player, null); return; }
            if (player.Health < _health) { Stop(player, "Te han herido: dejas el blindaje."); return; }
            if (player.Position.DistanceTo(_playerAt) > 2.5f) { Stop(player, "Te has alejado del vehículo."); return; }
            if (!_animStarted && Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, Dict))
            {
                Function.Call(Hash.TASK_PLAY_ANIM, player, Dict, Clip, 8f, -8f, -1, 1, 0f, false, false, false);
                _animStarted = true;
            }
            float progress = Math.Max(0f, Math.Min(1f, (Game.GameTime - _startedAt) / (float)Math.Max(1, _endAt - _startedAt)));
            if (Game.GameTime < _endAt)
            {
                ActionBar.Draw("Blindando el vehículo", (_endAt - Game.GameTime) / 1000f, progress);
                return;
            }
            // Primero se libera y después se cobra: el final no puede ejecutarse dos veces.
            var finish = _finish;
            Stop(player, null);
            if (finish()) Notices.Good("Blindaje mejorado.");
            else Notices.Fail("Te faltan materiales.");
        }

        private void Stop(Ped player, string message)
        {
            Working = false;
            if (_animStarted) player.Task.ClearAnimation(Dict, Clip);
            Function.Call(Hash.REMOVE_ANIM_DICT, Dict);
            _vehicle = null;
            if (message != null) Notices.Warn(message);
        }
    }
}
