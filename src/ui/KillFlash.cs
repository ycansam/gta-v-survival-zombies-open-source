using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Ui
{
    /// <summary>Velo ámbar tenue que se desvanece en cada muerte causada por el jugador (tiros, golpes, explosión o atropello).</summary>
    internal sealed class KillFlash
    {
        private const int ScanMs = 100, FadeMs = 450;
        // Opacidad máxima de 0 a 255: subir para que se note más.
        private const int Peak = 28;

        // Los que se han visto vivos: un cadáver que ya estaba ahí no destella.
        private HashSet<int> _alive = new HashSet<int>();
        private int _nextScan, _until;

        public void Update(Ped player)
        {
            Fade();
            if (Game.GameTime < _nextScan) return;
            _nextScan = Game.GameTime + ScanMs;

            var alive = new HashSet<int>();
            bool killed = false;
            foreach (var ped in World.GetAllPeds())
            {
                if (ped.Handle == player.Handle || !ped.Exists()) continue;
                if (!ped.IsDead) alive.Add(ped.Handle);
                else if (_alive.Contains(ped.Handle)) killed |= KilledBy(ped, player);
            }
            _alive = alive;
            if (killed) _until = Game.GameTime + FadeMs;
        }

        private static bool KilledBy(Ped ped, Ped player)
        {
            int source = Function.Call<int>(Hash.GET_PED_SOURCE_OF_DEATH, ped);
            var ride = player.CurrentVehicle;
            return source == player.Handle || ride != null && source == ride.Handle;
        }

        private void Fade()
        {
            int left = _until - Game.GameTime;
            if (left <= 0) return;
            UiKit.Cover(0f, 720f, Color.FromArgb(Peak * left / FadeMs, 255, 196, 70));
        }
    }
}
