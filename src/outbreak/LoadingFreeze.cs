using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Scenario
{
    /// <summary>
    /// Mientras dura la pantalla de carga el mundo está parado: el jugador es invulnerable y no se mueve, el reloj no avanza y
    /// ningún personaje actúa (infectados, NPC, vehículos que conducen otros). Se suelta cuando la pantalla ya se ve.
    /// </summary>
    internal sealed class LoadingFreeze
    {
        private const int EveryMs = 120;
        private const float Reach = 450f;
        private readonly HashSet<int> _held = new HashSet<int>();
        private bool _playerHeld, _clock;
        private int _next;

        public void Update(Ped player, bool loading, bool screenVisible, IEnumerable<Ped> horde)
        {
            if (loading) { Hold(player, horde); return; }
            if (!screenVisible) return;
            Release(player);
        }

        private void Hold(Ped player, IEnumerable<Ped> horde)
        {
            if (!_clock) { Function.Call(Hash.PAUSE_CLOCK, true); _clock = true; }
            Function.Call(Hash.SET_PLAYER_INVINCIBLE, Game.Player, true);
            if (!_playerHeld)
            {
                _playerHeld = true;
                _playerHeldByUs = !player.IsPositionFrozen;
                player.IsPositionFrozen = true;
            }
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EveryMs;
            foreach (var ped in horde.Concat(World.GetNearbyPeds(player.Position, Reach)))
            {
                if (ped == null || !ped.Exists() || ped.Handle == player.Handle || ped.IsDead) continue;
                if (ped.IsPositionFrozen || _held.Contains(ped.Handle)) continue;
                _held.Add(ped.Handle);
                ped.IsPositionFrozen = true;
            }
        }

        private bool _playerHeldByUs;

        /// <summary>Suelta todo aunque la carga no haya terminado.</summary>
        public void Cancel(Ped player) => Release(player);

        private void Release(Ped player)
        {
            if (!_clock && _held.Count == 0 && !_playerHeldByUs) return;
            foreach (int handle in _held)
            {
                var ped = Entity.FromHandle(handle);
                if (ped != null && ped.Exists()) ped.IsPositionFrozen = false;
            }
            _held.Clear();
            if (_playerHeldByUs) player.IsPositionFrozen = false;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("reloj suelto");
            _playerHeld = _playerHeldByUs = false;
            if (_clock) Function.Call(Hash.PAUSE_CLOCK, false);
            _clock = false;
            Function.Call(Hash.SET_PLAYER_INVINCIBLE, Game.Player, false);
        }
    }
}
