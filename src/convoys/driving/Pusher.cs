using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>Embiste en línea recta lo que se puede mover (coches parados, barriles, vallas sueltas) en vez de rodearlo.</summary>
    internal sealed class Pusher
    {
        private const float Reach = 22f, Speed = 4f, Lead = 22f;
        private const int Straight = 16777216, LimitMs = 12000, StuckMs = 3000, SettleMs = 1500;

        private int _until, _stuckSince, _clearSince, _cool;
        private Entity _target;

        public bool Busy => _until != 0;
        public Vector3 Aim { get; private set; }

        /// <returns>Verdadero cuando ya ha pasado o se rinde.</returns>
        public bool Update(Ped driver, Vehicle truck, Fan fan)
        {
            int now = Game.GameTime;
            if (!Busy)
            {
                if (now < _cool || fan.PushDistance > Reach || fan.FreeAhead < fan.PushDistance + 4f) return false;
                _until = now + LimitMs;
                _stuckSince = _clearSince = 0;
                _target = fan.PushEntity;
                Order(driver, truck);
                return false;
            }
            if (fan.PushDistance > Reach * 1.5f)
            {
                if (_clearSince == 0) _clearSince = now;
                if (now - _clearSince > SettleMs) return Finish(now);
            }
            else _clearSince = 0;
            if (fan.FreeAhead < 6f && fan.PushDistance > fan.FreeAhead) return Finish(now);
            if (truck.Speed < 0.6f)
            {
                if (_stuckSince == 0) _stuckSince = now;
                if (now - _stuckSince > StuckMs)
                {
                    Classifier.GiveUp(_target);
                    return Finish(now);
                }
            }
            else _stuckSince = 0;
            if (now > _until) return Finish(now);
            Order(driver, truck);
            return false;
        }

        public void Stop() => _until = 0;

        private bool Finish(int now)
        {
            _until = 0;
            _cool = now + 1000;
            return true;
        }

        private void Order(Ped driver, Vehicle truck)
        {
            var forward = truck.ForwardVector;
            forward.Z = 0f;
            forward.Normalize();
            var aim = truck.Position + forward * Lead;
            if (aim.DistanceTo2D(Aim) < 4f && Busy && Aim != Vector3.Zero) return;
            Aim = aim;
            Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, driver, truck, aim.X, aim.Y, aim.Z,
                Speed, 0, truck.Model.Hash, Straight, 2f, 100f);
        }
    }
}
