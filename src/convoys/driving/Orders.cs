using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// La única que da órdenes de conducción al camión. Reemite una tarea solo si cambia el modo o el destino
    /// se mueve de verdad; la velocidad se cambia sin reiniciar la tarea.
    /// </summary>
    internal sealed class Orders
    {
        // Esquiva vehículos y objetos y cambia de carril, sin atajos ni salirse de la calle.
        private const int Style = 4 | 8 | 32 | 524288, Straight = 16777216;
        private const int DebounceMs = 600, HaltMs = 2500, FollowMs = 300;

        private readonly Ped _driver;
        private readonly Vehicle _truck;
        private string _mode = "";
        private Vector3 _aim;
        private int _issued;
        private float _speed = -1f;
        private bool _halted;

        public Orders(Ped driver, Vehicle truck)
        {
            _driver = driver;
            _truck = truck;
        }

        public string Mode => _mode;

        /// <summary>La velocidad que se le ha pedido; 0 si está parado o marcha atrás.</summary>
        public float Commanded { get; private set; }

        /// <summary>Olvida lo ordenado: la próxima orden se da entera.</summary>
        public void Reset()
        {
            _mode = "";
            Unhalt();
        }

        // El freno de BRING_VEHICLE_TO_HALT sigue mandando hasta que caduca: sin quitarlo, al arrancar acelera contra él (quema rueda).
        private void Unhalt()
        {
            if (!_halted) return;
            _halted = false;
            Function.Call(Hash.STOP_BRINGING_VEHICLE_TO_HALT, _truck);
        }

        public void Cruise(Vector3 aim, float speed)
        {
            if (!Due("crucero", aim, 60f)) return;
            Issue("crucero", aim);
            Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, _driver, _truck,
                aim.X, aim.Y, aim.Z, speed, Style, 20f);
            Speed(speed);
        }

        /// <summary>Sigue nuestra ruta con puntos cercanos en línea recta: la IA del juego no elige otro camino.</summary>
        public void Follow(Vector3 aim, float speed)
        {
            if (!Due("ruta", aim, 4f)) return;
            Issue("ruta", aim);
            Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, _driver, _truck, aim.X, aim.Y, aim.Z,
                speed, 0, _truck.Model.Hash, Straight, 1f, 1000f);
            Speed(speed);
        }

        public void Path(Vector3 aim, float speed)
        {
            if (!Due("camino", aim, 8f)) return;
            Issue("camino", aim);
            Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, _driver, _truck, aim.X, aim.Y, aim.Z,
                speed, 0, _truck.Model.Hash, Straight, 2f, 100f);
            Speed(speed);
        }

        /// <summary>Cambia la velocidad de la tarea en curso sin reiniciarla.</summary>
        public void Speed(float speed)
        {
            Commanded = speed;
            if (_speed >= 0f && Math.Abs(speed - _speed) < 0.75f) return;
            _speed = speed;
            Function.Call(Hash.SET_DRIVE_TASK_CRUISE_SPEED, _driver, speed);
        }

        /// <summary>Se quita la conducción del juego: el camión lo lleva otro a mano.</summary>
        public void Free()
        {
            Unhalt();
            if (_mode == "libre") return;
            _mode = "libre";
            Commanded = 0f;
            _driver.Task.ClearAll();
        }

        public void Reverse(int ms) => Temp("atrás", 3, ms);

        public void Brake(int ms) => Temp("freno", 1, ms);

        public void Halt()
        {
            if (_mode == "parado" && Game.GameTime - _issued < HaltMs - 500) return;
            _mode = "parado";
            _issued = Game.GameTime;
            Commanded = 0f;
            _halted = true;
            Function.Call(Hash.BRING_VEHICLE_TO_HALT, _truck, 4f, HaltMs, false);
        }

        private void Temp(string mode, int action, int ms)
        {
            Unhalt();
            _mode = mode;
            _issued = Game.GameTime;
            _speed = -1f;
            Commanded = 0f;
            Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, _driver, _truck, action, ms);
        }

        // Cambiar de modo es inmediato; mover el destino, no más de una vez cada pocos ticks.
        private bool Due(string mode, Vector3 aim, float moved) =>
            _mode != mode || aim.DistanceTo2D(_aim) > moved && Game.GameTime - _issued >= (mode == "ruta" ? FollowMs : DebounceMs);

        private void Issue(string mode, Vector3 aim)
        {
            Unhalt();
            _mode = mode;
            _aim = aim;
            _issued = Game.GameTime;
            _speed = -1f;
        }
    }
}
