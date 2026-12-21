using GTA;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Companion
{
    /// <summary>Mordisco controlado: los infectados tienen IA propia, así que el daño se aplica a mano.</summary>
    internal sealed class DogBite
    {
        private const float Reach = 1.8f;
        private const int Damage = 35, CooldownMs = 600;
        private int _nextAt, _bitten;

        public void Update(Ped dog, Ped target)
        {
            if (target == null || !target.Exists() || target.IsDead || Game.GameTime < _nextAt) return;
            if (dog.Position.DistanceTo(target.Position) > Reach) return;
            _nextAt = Game.GameTime + CooldownMs;
            Apply(dog, target);
        }

        /// <summary>Daño de un mordisco (lo llama el ataque animado o, sin animación, el enfriamiento).</summary>
        public void Apply(Ped dog, Ped target)
        {
            if (target == null || !target.Exists() || target.IsDead) return;
            if (_bitten != target.Handle)
            {
                _bitten = target.Handle;
                Breadcrumb.Step($"perro: primer mordisco a {target.Handle} (vida {target.Health})");
            }
            int before = target.Health;
            target.ApplyDamage(Damage);
            // Si ApplyDamage no baja la vida (armadura, protección), se baja directamente.
            if (target.Exists() && !target.IsDead && target.Health >= before)
            {
                if (before - Damage <= 0) target.Kill();
                else target.Health = before - Damage;
            }
        }
    }
}
