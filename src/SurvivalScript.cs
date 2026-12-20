using UltimoRefugio.Config;
using System;
using System.IO;
using System.Windows.Forms;
using GTA;
using GTA.Native;
using UltimoRefugio.Menus;
using UltimoRefugio.Saves;
using UltimoRefugio.Spawning;

namespace UltimoRefugio
{
    /// <summary>Arranca solo al tener el control; se aparta durante las misiones. F10 lo apaga.</summary>
    public sealed class SurvivalScript : Script
    {
        private readonly GamepadInput _pad = new GamepadInput();
        private readonly GameMenu _menu = new GameMenu();
        private Survival _survival;
        private bool _disabled;
        private bool _resume = true;
        private int _moneyAtDeath;
        // Tras morir la pantalla sigue en negro: se carga sin esperar a que aclare.
        private bool _revived;
        private const int GraceMs = 10000;
        private bool _died;
        private int _graceUntil;

        private readonly Character.Immortality _immortality;

        public SurvivalScript()
        {
            _immortality = new Character.Immortality(Path.Combine(BaseDirectory, "UltimoRefugio", "inmortal.txt"));
            Tick += OnTick;
            KeyDown += OnKeyDown;
            // Recarga en vivo: se guarda dónde está el jugador y no se le cambia el cuerpo,
            // porque al abortar ya no se puede esperar a que cargue un modelo.
            Aborted += (s, e) =>
            {
                Respawn.Release();
                _survival?.Stop(Game.Player.Character.IsAlive && Game.Player.CanControlCharacter
                    ? Game.Player.Character : null, false);
            };
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (_disabled || Game.IsLoading) return;
            try
            {
                Run();
            }
            // Recargar el mod corta el hilo a propósito: no es un fallo.
            catch (Exception error) when (!(error is System.Threading.ThreadAbortException))
            {
                Fail(error);
            }
        }

        // Se anota el fallo y se para sin guardar, para no estropear la partida con un estado a medias.
        private void Fail(Exception error)
        {
            File.AppendAllText(Path.Combine(BaseDirectory, "UltimoRefugio", "error.txt"),
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{error}\n\n");
            _disabled = true;
            Respawn.Release();
            var broken = _survival;
            _survival = null;
            GTA.UI.Screen.FadeIn(500);
            GTA.UI.Notification.Show("~r~Último Refugio ha fallado y se ha detenido sin guardar.");
            broken?.Discard();
        }

        private void Run()
        {
            var player = Game.Player.Character;
            if (player.IsDead)
            {
                if (_survival == null) return;
                Reload();
                _moneyAtDeath = Game.Player.Money;
                Respawn.Revive(player);
                _revived = true;
                _died = true;
                return;
            }
            if (Function.Call<bool>(Hash.GET_MISSION_FLAG))
            {
                Respawn.Release();
                Stop(false);
                return;
            }
            if (_survival == null)
            {
                if (!_revived && (!Game.Player.CanControlCharacter || !GTA.UI.Screen.IsFadedIn)) return;
                _revived = false;
                _survival = new Survival(new SaveFile(SavePath),
                    Path.Combine(BaseDirectory, "UltimoRefugio"));
                _survival.Start(player, _resume, _died);
                // Unos segundos para reaccionar tras volver.
                if (_died) _graceUntil = Game.GameTime + GraceMs;
                _died = false;
                _resume = false;
                if (Game.Player.Money < _moneyAtDeath) Game.Player.Money = _moneyAtDeath;
                _moneyAtDeath = 0;
            }
            Respawn.Hold();
            _immortality.Heal(player);
            if (_survival.Downed(player))
            {
                _died = true;
                Reload();
                return;
            }
            _survival.Update(Game.Player.Character);
            player = Game.Player.Character;
            if (_survival.Creating) return;
            // La cruceta navega la mochila: ahí no puede abrir además el menú.
            var choice = _survival.Talking || _survival.Bag.IsOpen ? MenuChoice.None : _menu.Update();
            // Con el menú o una conversación abiertos nadie puede hacerte daño.
            _survival.Bag.Update(player);
            bool busy = _menu.IsOpen || _survival.Talking || _survival.Bag.IsOpen;
            busy |= Game.GameTime < _graceUntil || _immortality.On;
            if (player.IsInvincible != busy) player.IsInvincible = busy;
            if (_survival.Talking) return;
            if (choice == MenuChoice.Save) _survival.SaveGame(player, true);
            else if (choice == MenuChoice.Load) Reload();
            else if (choice == MenuChoice.Customize) _survival.Customize();
            else if (choice == MenuChoice.NewGame) NewGame();
            else if (choice == MenuChoice.Bag) _survival.Bag.Toggle();
            if (_survival == null || _menu.IsOpen || _survival.Bag.IsOpen) return;
            var action = _pad.Read();
            if (action == PadAction.Interact) _survival.Interact(player);
            else if (action == PadAction.Refuge) _survival.HoldRefuge(player);
            else if (action == PadAction.Save) _survival.SaveGame(player, true);
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Controls.Toggle)
            {
                _disabled = !_disabled;
                if (_disabled)
                {
                    Respawn.Release();
                    Stop(true);
                }
                return;
            }
            if (_survival == null || _survival.Creating || _survival.Talking) return;
            if (e.KeyCode == Controls.Menu && !_survival.Bag.IsOpen && !_survival.Talking) _menu.Toggle();
            if (e.KeyCode == Controls.NightFilter) _survival.NextNightLook();
            if (e.KeyCode == Controls.Immortal) _immortality.Toggle();
            if (e.KeyCode == Controls.DayNight)
            {
                bool night = World.CurrentTimeOfDay.Hours >= 21 || World.CurrentTimeOfDay.Hours < 6;
                GTA.Native.Function.Call(GTA.Native.Hash.SET_CLOCK_TIME, night ? 12 : 23, 0, 0);
                GTA.UI.Screen.ShowSubtitle(night ? "Día" : "Noche");
            }
            if (e.KeyCode == Controls.Decor)
                GTA.UI.Screen.ShowSubtitle(e.Shift ? _survival.Decor.Reprobe() : e.Control ? _survival.Decor.Capture(Game.Player.Character.Position) : _survival.Decor.Cycle());
            if (e.KeyCode == Controls.Debug) _survival.DebugMap.Toggle();
            if (e.KeyCode == Controls.Repair) _survival.RepairVehicle(Game.Player.Character);
            if (e.KeyCode == Controls.Headlights) _survival.Headlights.Toggle(Game.Player.Character);
            if (e.KeyCode == Controls.TestGate) _survival.TestGate(Game.Player.Character, e.Shift);
            if (e.KeyCode == Controls.Backpack && !_menu.IsOpen && !_survival.Talking) _survival.Bag.Toggle();
            if (e.KeyCode == Controls.RaiseTents || e.KeyCode == Controls.LowerTents)
                GTA.UI.Screen.ShowSubtitle(PropKeeper.Nudge(Game.Player.Character.Position, e.KeyCode == Controls.RaiseTents ? 0.1f : -0.1f));
            if (_menu.IsOpen || _survival.Bag.IsOpen) return;
            if (e.KeyCode == Controls.Load)
            {
                // Cargar: se descarta lo jugado y se arranca de nuevo desde el archivo.
                Reload();
                return;
            }
            if (e.KeyCode == Controls.Save) _survival.SaveGame(Game.Player.Character, true);
            else if (e.KeyCode == Controls.Interact) _survival.Interact(Game.Player.Character);
            else if (e.KeyCode == Controls.PlaceRefuge) _survival.PlaceRefuge(Game.Player.Character);
            else if (e.KeyCode == Controls.UpgradeRefuge) _survival.UpgradeRefuge(Game.Player.Character);
        }

        // Se descarta lo jugado sin escribir y se arranca de nuevo desde el archivo.
        private void Reload()
        {
            if (_survival == null) return;
            _survival.Discard();
            _survival = null;
            _resume = true;
        }

        private string SavePath => Path.Combine(BaseDirectory, "UltimoRefugio.save");

        // La partida anterior se aparta por si se quiere recuperar a mano.
        private void NewGame()
        {
            _survival.Discard();
            _survival = null;
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath + ".old");
                File.Move(SavePath, SavePath + ".old");
            }
            // El mundo de la partida anterior se borra entero: el nuevo se genera al arrancar.
            var world = Path.Combine(BaseDirectory, "UltimoRefugio", "partida");
            if (Directory.Exists(world)) Directory.Delete(world, true);
            _resume = false;
        }

        private void Stop(bool keepPosition)
        {
            _survival?.Stop(keepPosition ? Game.Player.Character : null);
            _survival = null;
        }
    }
}
