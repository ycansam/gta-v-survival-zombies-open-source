using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using UltimoRefugio.Infected;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Companion
{
    /// <summary>Perro compañero: orquesta las piezas; la decisión vive en <see cref="DogBrain"/>.</summary>
    internal sealed class DogCompanion
    {
        private const int ThinkMs = 250;
        private readonly DogSafety _safety;
        private readonly DogSpawner _spawner;
        private readonly DogTargets _targets;
        private readonly DogBrain _brain = new DogBrain();
        private readonly DogOrders _orders = new DogOrders();
        private readonly DogBite _bite = new DogBite();
        private readonly DogAttack _attack;
        private readonly DogTether _tether = new DogTether();
        private readonly DogRide _ride = new DogRide();
        private readonly DogHome _home;
        private readonly DogRefuge _refuge;
        private int _nextAt, _boarded;

        /// <param name="refugePosition">Posición del refugio asignado, o nulo si no hay.</param>
        public DogCompanion(Horde horde, Factions factions, Func<Vector3?> refugePosition)
        {
            var look = new DogLook();
            _home = new DogHome(look);
            Preview = new DogPreview(look);
            _safety = new DogSafety(factions);
            _spawner = new DogSpawner(_safety, look);
            _refuge = new DogRefuge(_home, _spawner, refugePosition);
            _targets = new DogTargets(horde);
            _attack = new DogAttack(_bite);
        }

        /// <summary>Perro de muestra para la pantalla de creación.</summary>
        public DogPreview Preview { get; }

        public string SaveLine => _home.SaveLine;

        public void Load(Dictionary<string, string> data) => _home.Load(data);

        /// <summary>Motivo por el que no se puede mandar al refugio ahora, o nulo.</summary>
        public string WhyCannotSend(Ped player) => _refuge.WhyNot(player);

        public void SendToRefuge()
        {
            if (_spawner.Alive) _attack.Cancel(_spawner.Ped);
            _refuge.Send();
            _orders.Reset(); _targets.Reset();
        }

        public bool CanCall(Ped player) => _refuge.CanCall(player);

        public void Call() { _refuge.Call(); _orders.Reset(); _tether.Reset(_spawner.Ped); }

        public void DrawRefuge(Ped player, float progress, string keyLabel) => _refuge.Draw(player, progress, keyLabel);

        public void Update(Ped player)
        {
            if (Ui.UiModal.Allows(Actions.ActionId.DogLook)) _spawner.PollLook();
            if (Game.GameTime < _nextAt) return;
            _nextAt = Game.GameTime + ThinkMs;
            if (!player.Exists() || player.IsDead) return;
            if (_home.AtRefuge)
            {
                if (_spawner.Alive) _safety.Apply(_spawner.Ped, false);
                if (_refuge.Update(player)) return;
            }
            _spawner.Ensure(player);
            if (!_spawner.Alive) return;
            var dog = _spawner.Ped;
            _safety.Apply(dog, false);
            if (player.IsInVehicle())
            {
                var car = player.CurrentVehicle;
                // Cambio de vehículo: se suelta y se vuelve a decidir.
                if (_ride.Active && !_ride.IsIn(car)) { _ride.Release(dog, player, "cambio de vehículo"); _boarded = 0; }
                if (car != null && _boarded != car.Handle)
                {
                    _boarded = car.Handle;
                    _orders.Reset(); _targets.Reset();
                    // Sube con animaciones si se puede; si no, se oculta como siempre.
                    // Si venía oculto (otro vehículo), se le devuelve el cuerpo antes de intentar subirlo.
                    if (_spawner.Hidden) _spawner.Show(player);
                    if (!_ride.Start(dog, car)) _spawner.Hide();
                }
                if (_ride.Active) { if (!_ride.Update(dog, player) && !_spawner.Hidden) _spawner.Hide(); }
                else if (_spawner.Hidden) _spawner.Carry(player);
                var inCar = DogContext.Read(player, false);
                inCar.DogRides = _ride.Active;
                _brain.Decide(inCar);
                return;
            }
            _boarded = 0;
            if (_ride.Active)
            {
                _brain.Decide(DogContext.Read(player, false));
                if (_ride.Exit(dog, player)) return;
                _orders.Reset(); _tether.Reset(dog);
            }
            if (_spawner.Hidden) { _spawner.Show(player); _orders.Reset(); _tether.Reset(dog); }
            var target = _targets.Pick(dog, player);
            bool attackingNear = target != null && _brain.State == DogState.Attack && target.Position.DistanceTo(player.Position) < 10f;
            var action = _tether.Evaluate(dog, player, attackingNear);
            if (action == TetherAction.Teleport)
            {
                _attack.Cancel(dog);
                if (_spawner.TeleportBehind(player, _tether.Cause)) { _orders.Reset(); _tether.Reset(dog); }
                return;
            }
            var state = _brain.Decide(DogContext.Read(player, target != null));
            // Visible y lejos: corre hasta el jugador en vez de teletransportarse.
            if (action == TetherAction.Run) { _attack.Cancel(dog); _orders.Apply(dog, player, DogState.FleeWith, null); return; }
            if (state != DogState.Attack || target == null)
            {
                _attack.Cancel(dog);
                _orders.Apply(dog, player, state, target);
                return;
            }
            if (_attack.Update(dog, target)) _orders.Reset();
            else _orders.Apply(dog, player, state, target);
            if (!_attack.Available) _bite.Update(dog, target);
        }

        /// <summary>Retira al perro del mundo (descarte de partida o cambio de personaje).</summary>
        public void Clear()
        {
            if (_spawner.Alive) _ride.Release(_spawner.Ped, null, "limpieza");
            _spawner.Delete();
            _targets.Reset();
            _orders.Reset();
        }
    }
}
