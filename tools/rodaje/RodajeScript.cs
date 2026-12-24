using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;

namespace Rodaje
{
    /// <summary>
    /// F11 rueda la escaleta (o la corta). scripts/UltimoRefugio/rodaje.ini: ffmpeg=…, salida=… y, para repetir
    /// solo algunas tomas, tomas=05_primer_plano,19_final.
    /// </summary>
    public sealed class RodajeScript : Script
    {
        private const int SettleMs = 14000, DressMs = 6000, LeadMs = 800;
        private bool _asked, _rolling;

        public RodajeScript()
        {
            Tick += (s, e) => { if (_asked) { _asked = false; Roll(); } };
            KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.F11) return;
                if (_rolling) _rolling = false;
                else _asked = true;
            };
            Aborted += (s, e) => AppDomain.CurrentDomain.SetData("ur_rodaje", false);
        }

        private void Roll()
        {
            var scene = new Scene();
            var rig = new CameraRig();
            Recorder recorder = null;
            var player = Game.Player.Character;
            var home = player.Position;
            var clock = World.CurrentTimeOfDay;
            _rolling = true;
            try
            {
                var settings = File.ReadAllLines(Path.Combine(BaseDirectory, "UltimoRefugio", "rodaje.ini"))
                    .Select(l => l.Split(new[] { '=' }, 2)).Where(p => p.Length == 2)
                    .ToDictionary(p => p[0].Trim(), p => p[1].Trim());
                recorder = new Recorder(settings["ffmpeg"], settings["salida"]);
                settings.TryGetValue("tomas", out string only);
                var shots = ShotList.All.Where(s => string.IsNullOrEmpty(only) || only.Split(',').Contains(s.Id)).ToList();
                AppDomain.CurrentDomain.SetData("ur_rodaje", true);
                rig.Start();
                foreach (var shot in shots)
                {
                    scene.Setup(shot);
                    Hold(scene, rig, shot, SettleMs);
                    scene.Dress(shot);
                    Hold(scene, rig, shot, DressMs);
                    if (!_rolling) break;
                    recorder.Start(shot.Id, LeadMs / 1000f + shot.Seconds + 2f);
                    Hold(scene, rig, shot, LeadMs);
                    scene.Action(shot);
                    Move(scene, rig, shot);
                    if (!recorder.Stop()) throw new InvalidOperationException("ffmpeg no ha grabado " + shot.Id);
                }
            }
            catch (Exception error) when (!(error is System.Threading.ThreadAbortException))
            {
                File.AppendAllText(Path.Combine(BaseDirectory, "UltimoRefugio", "rodaje-error.txt"), $"{DateTime.Now}\n{error}\n\n");
                GTA.UI.Notification.Show("Rodaje parado: ver rodaje-error.txt");
            }
            finally
            {
                recorder?.Stop();
                rig.Release();
                scene.Restore();
                player.Position = home;
                // Se deja con la vida llena: devolverle la que tenía podía matarlo nada más volver.
                if (player.IsAlive) player.Health = player.MaxHealth;
                Function.Call(Hash.SET_CLOCK_TIME, clock.Hours, clock.Minutes, 0);
                AppDomain.CurrentDomain.SetData("ur_rodaje", false);
                _rolling = false;
            }
        }

        // Si aun así el personaje muere, se corta el rodaje entero.
        private bool Alive()
        {
            var player = Game.Player.Character;
            if (player.IsDead) _rolling = false;
            else player.Health = player.MaxHealth;
            return _rolling;
        }

        // Espera con la cámara ya en la pose inicial.
        private void Hold(Scene scene, CameraRig rig, Shot shot, int ms)
        {
            var clock = Stopwatch.StartNew();
            while (Alive() && clock.ElapsedMilliseconds < ms)
            {
                scene.Keep(shot);
                var anchor = scene.Anchor(shot, out float heading);
                rig.Frame(shot.From, shot.From, 0f, anchor, heading, true);
                Wait(0);
            }
        }

        private void Move(Scene scene, CameraRig rig, Shot shot)
        {
            var clock = Stopwatch.StartNew();
            float length = shot.Seconds * 1000f;
            scene.Anchor(shot, out float fixedHeading);
            while (Alive() && clock.ElapsedMilliseconds < length)
            {
                scene.Keep(shot);
                Vector3 anchor = scene.Anchor(shot, out float heading);
                // El rumbo del coche o la persona se congela al empezar: si no, la cámara da bandazos al girar.
                rig.Frame(shot.From, shot.To, clock.ElapsedMilliseconds / length, anchor,
                    shot.Anchor == Anchor.Car ? heading : fixedHeading, false);
                Wait(0);
            }
        }
    }
}
