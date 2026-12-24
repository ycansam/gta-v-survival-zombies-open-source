using UltimoRefugio.Config;

namespace UltimoRefugio.Infected
{
    /// <summary>El sitio en alto al que la horda ha renunciado: los de abajo no vuelven a por quien está allí.</summary>
    internal sealed class HighGround
    {
        private bool _active;
        private float _x, _y, _z;
        private int _declaredAt, _reachedAt = -100000;

        /// <summary>Alguien ha llegado hasta la presa: el sitio sí se alcanza.</summary>
        public void Reached(int now)
        {
            _reachedAt = now;
            Clear();
        }

        public bool Declare(int now, float x, float y, float z)
        {
            if (now - _reachedAt < PursuitSettings.ReachedMs) return false;
            _active = true;
            _declaredAt = now;
            _x = x;
            _y = y;
            _z = z;
            return true;
        }

        /// <summary>Se olvida si la presa baja, se va, hace ruido fuerte, sube a un vehículo o pasa el tiempo.</summary>
        public void Follow(int now, float x, float y, float z, int strongAt, bool onFoot)
        {
            if (!_active) return;
            float dx = x - _x, dy = y - _y;
            if (now - _declaredAt > PursuitSettings.RefuseMs || z < _z - PursuitSettings.RefuseDrop
                || dx * dx + dy * dy > PursuitSettings.RefuseRadius * PursuitSettings.RefuseRadius
                || strongAt > _declaredAt || !onFoot)
                Clear();
        }

        public bool Refuses(float hunterZ, float preyZ) => _active && preyZ - hunterZ > PursuitSettings.Rise;

        public void Clear() => _active = false;
    }
}
