using System;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Companion
{
    /// <summary>
    /// El perro mandado al refugio: se aleja corriendo, deja de existir en el mundo y reaparece tumbado junto al refugio
    /// cuando el jugador se acerca. Desde ahí se le puede llamar para que vuelva a seguirle.
    /// </summary>
    internal sealed class DogRefuge
    {
        private const float SpawnDistance = 80f, DespawnDistance = 130f, CallDistance = 3.5f, LabelDistance = 25f;
        private const float GoneDistance = 45f;
        private const int SeenLeaveMs = 14000, UnseenLeaveMs = 5000;
        private const string RestScenario = "WORLD_DOG_SITTING_ROTTWEILER";

        private readonly DogHome _home;
        private readonly DogSpawner _spawner;
        private readonly Func<Vector3?> _refuge;
        private bool _leaving, _posed;
        private int _leaveStart;

        public DogRefuge(DogHome home, DogSpawner spawner, Func<Vector3?> refuge)
        {
            _home = home;
            _spawner = spawner;
            _refuge = refuge;
        }

        public bool Leaving => _leaving;

        /// <summary>Motivo por el que no se puede mandar al perro ahora, o nulo.</summary>
        public string WhyNot(Ped player)
        {
            if (_refuge() == null) return "Necesitas un refugio asignado (fíjalo con B o mantén la cruceta derecha).";
            if (_home.AtRefuge) return "El perro ya está en el refugio.";
            if (player.IsInVehicle()) return "Bájate del vehículo para mandar al perro.";
            return null;
        }

        /// <summary>Lo manda al refugio: si está en el mundo se aleja corriendo antes de desaparecer.</summary>
        public void Send()
        {
            _home.AtRefuge = true;
            _posed = false;
            Breadcrumb.Step("perro: mandado al refugio");
            if (!_spawner.Alive) return;
            if (_spawner.Hidden) { _spawner.Delete(); return; }
            _leaving = true;
            _leaveStart = Game.GameTime;
            _leaveAnnounced = false;
        }

        private bool _leaveAnnounced;

        /// <summary>Llamado en cada decisión mientras el perro está «en el refugio»; falso si ya no lo está (refugio perdido).</summary>
        public bool Update(Ped player)
        {
            var home = _refuge();
            if (home == null)
            {
                Breadcrumb.Step("perro: refugio perdido, vuelve con el jugador");
                Recall();
                return false;
            }
            if (_leaving) { Leave(player); return true; }
            float d = player.Position.DistanceTo(home.Value);
            if (_spawner.Alive)
            {
                if (d > DespawnDistance) { _spawner.Delete(); _posed = false; return true; }
                if (!_posed) Pose();
                return true;
            }
            _posed = false;
            if (d < SpawnDistance) _spawner.EnsureAt(home.Value, 1.5f, 3f);
            return true;
        }

        public bool CanCall(Ped player) =>
            _home.AtRefuge && !_leaving && _spawner.Alive && _posed && !player.IsInVehicle()
            && _spawner.Ped.Position.DistanceTo(player.Position) < CallDistance;

        /// <summary>Vuelve a seguir al jugador.</summary>
        public void Call()
        {
            Recall();
            GTA.UI.Notification.Show("El perro vuelve contigo.");
        }

        /// <summary>Etiqueta «Perro» y, si se puede llamar, el aviso de mantener.</summary>
        public void Draw(Ped player, float progress, string keyLabel)
        {
            if (!_home.AtRefuge || _leaving || !_spawner.Alive) return;
            var at = _spawner.Ped.Position;
            if (CanCall(player)) { WorldPrompt.Show("para llamar al perro", at + new Vector3(0f, 0f, 1.1f), progress, keyLabel); return; }
            if (at.DistanceTo(player.Position) > LabelDistance || !WorldPanel.Project(at + new Vector3(0f, 0f, 0.9f), out float sx, out float sy)) return;
            UiKit.Rect(sx - 34f, sy - 4f, 68f, 24f, Color.FromArgb(200, 16, 19, 25));
            UiKit.Text("Perro", sx, sy, 0.34f, UiTheme.Text, GTA.UI.Alignment.Center, true);
        }

        private void Recall()
        {
            _home.AtRefuge = false;
            _leaving = false;
            _posed = false;
            if (_spawner.Alive) _spawner.Ped.Task.ClearAll();
        }

        // Corre alejándose del jugador; desaparece cuando ya está lejos y fuera de vista, o pasado un tiempo.
        private void Leave(Ped player)
        {
            if (!_spawner.Alive) { _leaving = false; return; }
            var dog = _spawner.Ped;
            int elapsed = Game.GameTime - _leaveStart;
            if (!_leaveAnnounced)
            {
                _leaveAnnounced = true;
                var away = dog.Position + (dog.Position - player.Position).Normalized * 80f;
                Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, dog, away.X, away.Y, away.Z, 3f, -1, 0f, 0f);
            }
            bool seen = DogTether.Seen(dog, player);
            float d = dog.Position.DistanceTo(player.Position);
            if (elapsed >= SeenLeaveMs || elapsed >= UnseenLeaveMs && !seen || d > GoneDistance && !seen || player.IsInVehicle())
            {
                _leaving = false;
                _spawner.Delete();
            }
        }

        // Tumbado esperando; el ped nuevo ya está invulnerable por DogSafety.
        private void Pose()
        {
            _posed = true;
            var dog = _spawner.Ped;
            dog.Task.ClearAllImmediately();
            Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, dog, RestScenario, 0, true);
        }
    }
}
