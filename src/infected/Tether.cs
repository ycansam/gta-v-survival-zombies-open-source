using GTA;
using GTA.Math;
using UltimoRefugio.Config;

namespace UltimoRefugio.Infected
{
    /// <summary>Ata a un infectado a su puesto: si se aleja demasiado, deja lo que hace y vuelve.</summary>
    internal sealed class Tether
    {
        private const int ReorderMs = 3000;
        private readonly Vector3 _post;
        private bool _returning;
        private int _nextOrder;

        public Tether(Vector3 post) => _post = post;

        /// <returns>Verdadero mientras está volviendo: ese turno no piensa en nada más.</returns>
        public bool Recalls(InfectedPed member, Ped player)
        {
            var at = member.Ped.Position;
            float away = at.DistanceTo(_post);
            bool cornered = at.DistanceTo(player.Position) < BreederSettings.Cornered;
            if (_returning && (away < BreederSettings.Home || cornered))
            {
                _returning = false;
                member.Reorder();
            }
            else if (!_returning && away > BreederSettings.Leash && !cornered)
            {
                _returning = true;
                _nextOrder = 0;
            }
            if (!_returning) return false;
            // Otro aviso puede haberle dado una presa entretanto: se le repite la orden.
            if (member.Target != null || Game.GameTime >= _nextOrder)
            {
                _nextOrder = Game.GameTime + ReorderMs;
                member.Retreat(_post);
            }
            return true;
        }
    }
}
