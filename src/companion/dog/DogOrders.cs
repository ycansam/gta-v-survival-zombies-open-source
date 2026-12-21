using GTA;
using GTA.Native;

namespace UltimoRefugio.Companion
{
    /// <summary>Convierte el estado en tareas del juego sin repetir la que ya está dada.</summary>
    internal sealed class DogOrders
    {
        private const int RepeatMs = 3000;
        private DogState _state = DogState.Waiting;
        private int _target = -1, _kind, _issuedAt;
        private float _speed;

        public void Reset() { _state = DogState.Waiting; _target = -1; _kind = 0; }

        public void Apply(Ped dog, Ped player, DogState state, Ped target)
        {
            if (state == DogState.Waiting) return;
            if (state == DogState.Attack && target != null && target.Exists()) Strike(dog, target);
            else Move(dog, player, state);
        }

        private void Move(Ped dog, Ped player, DogState state)
        {
            float speed = state == DogState.FleeWith ? 3f : Speed(dog, player);
            float range = state == DogState.Close ? 1.2f : 2.5f;
            if (!Changed(state, -1, 1, speed)) return;
            Function.Call(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY, dog, player, 0f, -1.5f, 0f, speed, -1, range, true);
        }

        private void Strike(Ped dog, Ped target)
        {
            if (!Changed(DogState.Attack, target.Handle, 2, 3f)) return;
            // Solo acercamiento: con la relación Respect del grupo el juego puede abortar TASK_COMBAT_PED y dejarlo parado.
            Function.Call(Hash.TASK_GO_TO_ENTITY, dog, target, -1, 1.0f, 3f, 1073741824f, 0);
        }

        // Ritmo del jugador (1 andar, 2 correr, 3 sprint), más deprisa si se ha quedado atrás.
        private static float Speed(Ped dog, Ped player)
        {
            float v = player.Velocity.Length(), d = dog.Position.DistanceTo(player.Position);
            float tier = v < 2.6f ? 1f : v < 5.5f ? 2f : 3f;
            if (d > 12f) return 3f;
            return d > 6f && tier < 2f ? 2f : tier;
        }

        private bool Changed(DogState state, int target, int kind, float speed)
        {
            int age = Game.GameTime - _issuedAt;
            bool sameOrder = state == _state && target == _target && kind == _kind;
            // El ataque no se reemite: TASK_GO_TO_ENTITY ya sigue al objetivo. Un cambio de ritmo solo se aplica pasado 1 s.
            if (sameOrder && (state == DogState.Attack || age < RepeatMs && (speed == _speed || age < 1000))) return false;
            _state = state; _target = target; _kind = kind; _speed = speed;
            _issuedAt = Game.GameTime;
            return true;
        }
    }
}
