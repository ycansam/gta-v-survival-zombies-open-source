using UltimoRefugio.Config;
using System;
using System.IO;
using System.Windows.Forms;
using GTA;
using GTA.Native;
using UltimoRefugio.Menus;
using UltimoRefugio.Saves;
using UltimoRefugio.Spawning;
using UltimoRefugio.Startup;

namespace UltimoRefugio
{
    /// <summary>Arranca solo al tener el control; se aparta durante las misiones. F10 lo apaga.</summary>
    public sealed class SurvivalScript : Script
    {
        private readonly GamepadInput _pad = new GamepadInput();
        private readonly UltimoRefugio.Vehicles.KeyHold _claimHold = new UltimoRefugio.Vehicles.KeyHold(Controls.ClaimCar, 1500);
        private readonly UltimoRefugio.Vehicles.KeyHold _dogHold = new UltimoRefugio.Vehicles.KeyHold(Controls.DogCall, 1500);
        private readonly GameMenu _menu = new GameMenu();
        private Survival _survival;
        private readonly StartupFlow _startup;
        // El menú ya eligió partida: se entra aunque la pantalla siga en negro y sin mando.
        private bool _entering;
        private bool _disabled;
        private bool _resume = true;
        private int _moneyAtDeath;
        // Tras morir la pantalla sigue en negro: se carga sin esperar a que aclare.
        private bool _revived;
        private const int GraceMs = 10000;
        private bool _died;
        private int _graceUntil;

        private readonly Character.Immortality _immortality;
        private readonly Scenario.MissionLock _missions;

        public SurvivalScript()
        {
            UltimoRefugio.Diagnostics.Switches.Load(Path.Combine(BaseDirectory, "UltimoRefugio"));
            UltimoRefugio.Diagnostics.Breadcrumb.Step("interruptores: " + UltimoRefugio.Diagnostics.Switches.Summary());
            _immortality = new Character.Immortality(Path.Combine(BaseDirectory, "UltimoRefugio", "inmortal.txt"));
            _missions = new Scenario.MissionLock(Path.Combine(BaseDirectory, "UltimoRefugio", "misiones.txt"));
            // Menú principal: al abrir el juego; en una recarga solo con menu_al_recargar=1 en interruptores.txt; menu_principal=0 lo quita.
            bool first = SessionMarker.FirstRun(Path.Combine(BaseDirectory, "UltimoRefugio", "sesion.txt"));
            bool menu = UltimoRefugio.Diagnostics.Switches.On("menu_principal")
                && (first || UltimoRefugio.Diagnostics.Switches.Opt("menu_al_recargar"));
            _startup = new StartupFlow(new SaveSlots(BaseDirectory), menu);
            UltimoRefugio.Ui.UiModal.Register(() => _menu.IsOpen || _survival != null && _survival.ModalOpen);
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
            _startup.Close();
            GTA.UI.Screen.FadeIn(500);
            GTA.UI.Notification.Show("~r~Último Refugio ha fallado y se ha detenido sin guardar.");
            broken?.Discard();
        }

        private void Run()
        {
            var player = Game.Player.Character;
            _missions.Update(player);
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
                _startup.Close();
                Stop(false);
                return;
            }
            if (_survival == null)
            {
                if (_startup.Active)
                {
                    var outcome = _startup.Update();
                    if (outcome == StartOutcome.Waiting) return;
                    if (outcome == StartOutcome.Exit)
                    {
                        _disabled = true;
                        return;
                    }
                    _resume = _startup.Resume;
                    _entering = true;
                }
                if (!_revived && !_entering && (!Game.Player.CanControlCharacter || !GTA.UI.Screen.IsFadedIn)) return;
                _revived = false;
                _entering = false;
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
            UltimoRefugio.Ui.InteractionArbiter.Frame();
            UltimoRefugio.Ui.UiModal.Frame();
            UltimoRefugio.Ui.UiModal.Block();
            UltimoRefugio.Ui.Pointer.Frame(_survival != null && !_survival.UiBlocked);
            _survival.Update(Game.Player.Character);
            player = Game.Player.Character;
            if (_survival.Creating) return;
            // Pantalla de carga del mod: sin interfaz y sin entrada.
            if (_survival.UiBlocked)
            {
                _survival.CloseUi();
                if (_menu.IsOpen) _menu.Toggle();
                return;
            }
            // La cruceta navega la mochila: ahí no puede abrir además el menú.
            UltimoRefugio.Ui.SaveIndicator.Draw();
            var choice = _survival.ModalOpen || !_menu.IsOpen && UltimoRefugio.Ui.UiModal.Active ? MenuChoice.None : _menu.Update();
            // Con el menú o una conversación abiertos nadie puede hacerte daño.
            _survival.Bag.Update(player);
            _survival.Loot.Update(player);
            _survival.Corpse.Update(player);
            _survival.Storage.Update(player);
            bool busy = _menu.IsOpen || _survival.ModalOpen;
            busy |= Game.GameTime < _graceUntil || _immortality.On;
            if (player.IsInvincible != busy) player.IsInvincible = busy;
            if (_survival.Talking) return;
            if (choice == MenuChoice.Save) _survival.SaveGame(player, true);
            else if (choice == MenuChoice.Load) Reload();
            else if (choice == MenuChoice.Customize) _survival.Customize();
            else if (choice == MenuChoice.NewGame) NewGame();
            else if (choice == MenuChoice.Bag) _survival.Bag.Toggle();
            else if (choice == MenuChoice.PersonalCar) _survival.ClaimCar(player);
            else if (choice == MenuChoice.DogToRefuge) _survival.SendDogToRefuge(player);
            else if (choice == MenuChoice.LeaveInterior) _survival.LeaveInterior(player);
            if (_survival == null || UltimoRefugio.Ui.UiModal.Active) return;
            UltimoRefugio.Ui.ControlsStrip.Draw(player);
            bool pad = UltimoRefugio.Ui.InputGlyphs.Pad;
            var claim = _survival.ClaimableVehicle(player);
            // Un solo accionable a la vez (InteractionArbiter): solo el ganador dibuja su aviso y lee la entrada.
            bool claimWins = claim != null && UltimoRefugio.Ui.InteractionArbiter.Claim("hacer_mio", UltimoRefugio.Ui.InteractionArbiter.Vehicle, claim.Position.DistanceTo(player.Position));
            if (claim != null && !UltimoRefugio.Vehicles.VehicleCondition.IsWorking(claim, out _))
            {
                if (claimWins) UltimoRefugio.Ui.WorldPrompt.Show("Está roto: repáralo primero", player.Position + new GTA.Math.Vector3(0f, 0f, 1.9f));
                claim = null;
            }
            else if (!claimWins) claim = null;
            // Junto al perro del refugio, mantener lo llama a él (tiene prioridad sobre fijar o mejorar el refugio).
            bool dogCan = _survival.DogCallable(player);
            bool dogCall = claim == null && dogCan && UltimoRefugio.Ui.InteractionArbiter.Claim("perro", UltimoRefugio.Ui.InteractionArbiter.Vehicle - 1, 0f);
            string hold = claim != null ? "para hacer tuyo este vehículo" : dogCall ? null : pad ? _survival.RefugeHoldText(player) : null;
            if (claim == null && !dogCall && hold != null
                && !UltimoRefugio.Ui.InteractionArbiter.Claim("refugio", UltimoRefugio.Ui.InteractionArbiter.RefugePoint, 0f)) hold = null;
            var action = _pad.Read(claim != null ? PadAction.ClaimCar : dogCall ? PadAction.DogCall : hold != null ? PadAction.Refuge : PadAction.None);
            bool keyDog = _dogHold.Read(dogCall && !pad);
            if (!dogCan || dogCall || !UltimoRefugio.Ui.InteractionArbiter.Enabled)
                _survival.DrawDogPrompt(player, pad ? _pad.Progress : _dogHold.Progress, pad ? null : "Y");
            if (keyDog || action == PadAction.DogCall) _survival.CallDog();
            bool keyClaim = _claimHold.Read(claim != null && !pad);
            if (hold != null)
                UltimoRefugio.Ui.WorldPrompt.Show(hold, player.Position + new GTA.Math.Vector3(0f, 0f, 1.9f),
                    pad ? _pad.Progress : _claimHold.Progress, pad ? null : "G");
            _survival.DrawRefugePoints(player, hold != null && claim == null ? (pad ? _pad.Progress : _claimHold.Progress) : 0f);
            if (!pad && claim == null && !dogCall) _survival.DrawKeyboardRefugePrompt(player);
            _survival.DrawRefugeCost(claim == null && pad && hold != null && _pad.Progress > 0f);
            if (keyClaim && claim != null) _survival.ClaimNearby(claim);
            if (action == PadAction.Interact) { if (UltimoRefugio.Ui.InteractionArbiter.Allows(Survival.InteractId)) _survival.Interact(player); }
            else if (action == PadAction.Refuge) _survival.HoldRefuge(player);
            else if (action == PadAction.ClaimCar && claim != null) _survival.ClaimNearby(claim);
            else if (Game.LastInputMethod == InputMethod.GamePad
                && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Controls.PadBag)) _survival.Bag.Toggle();
            if (Game.LastInputMethod == InputMethod.GamePad && !UltimoRefugio.Ui.UiModal.Active && UltimoRefugio.Bag.Torch.Available
                && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Controls.PadFlashlight)) UltimoRefugio.Bag.Torch.Toggle();
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Controls.Toggle)
            {
                _disabled = !_disabled;
                if (_disabled)
                {
                    _startup.Close();
                    Respawn.Release();
                    Stop(true);
                }
                return;
            }
            if (_survival == null || _survival.Creating || _survival.Talking || _survival.UiBlocked) return;
            // La entrada es del elemento superior: con un desplegable o un panel abierto solo la tecla del propio panel lo cierra.
            if (UltimoRefugio.Ui.UiModal.Active)
            {
                bool alone = !Ui.InputFocus.Active;
                if (alone && e.KeyCode == Controls.Menu && _menu.IsOpen && !_survival.ModalOpen) _menu.Toggle();
                else if (alone && e.KeyCode == Controls.Backpack && _survival.Bag.IsOpen && !_menu.IsOpen && !_survival.OtherPanelOpen) _survival.Bag.Toggle();
                return;
            }
            if (e.KeyCode == Controls.Menu) _menu.Toggle();
            if (e.KeyCode == Controls.Backpack) _survival.Bag.Toggle();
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
            if (e.KeyCode == Controls.Engine && Game.Player.Character.IsInVehicle()) _survival.ToggleEngine(Game.Player.Character);
            if (e.KeyCode == Controls.Headlights) _survival.Headlights.Toggle(Game.Player.Character);
            if (e.KeyCode == Controls.Flashlight) UltimoRefugio.Bag.Torch.Toggle();
            if (e.KeyCode == Controls.TestGate) _survival.TestGate(Game.Player.Character, e.Shift);
            if (e.KeyCode == Controls.RaiseTents || e.KeyCode == Controls.LowerTents)
                GTA.UI.Screen.ShowSubtitle(PropKeeper.Nudge(Game.Player.Character.Position, e.KeyCode == Controls.RaiseTents ? 0.1f : -0.1f));
            if (e.KeyCode == Controls.Load)
            {
                // Cargar: se descarta lo jugado y se arranca de nuevo desde el archivo.
                Reload();
                return;
            }
            if (e.KeyCode == Controls.Save) _survival.SaveGame(Game.Player.Character, true);
            else if (e.KeyCode == Controls.Interact) { if (UltimoRefugio.Ui.InteractionArbiter.Allows(Survival.InteractId)) _survival.Interact(Game.Player.Character); }
            else if (e.KeyCode == Controls.PlaceRefuge) { if (UltimoRefugio.Ui.InteractionArbiter.Allows("refugio")) _survival.PlaceRefuge(Game.Player.Character); }
            else if (e.KeyCode == Controls.UpgradeRefuge) { if (UltimoRefugio.Ui.InteractionArbiter.Allows("refugio")) _survival.UpgradeRefuge(Game.Player.Character); }
        }

        // Se descarta lo jugado sin escribir y se arranca de nuevo desde el archivo.
        private void Reload()
        {
            if (_survival == null) return;
            _survival.Discard();
            _survival = null;
            _resume = true;
        }

        // La partida activa es la del menú principal (guardados/slotN.save).
        private string SavePath => _startup.Slots.ActivePath;

        // La partida anterior queda en su hueco; la nueva empieza en otro, con su mundo aparte.
        private void NewGame()
        {
            _survival.Discard();
            _survival = null;
            _startup.Slots.Activate(_startup.Slots.Create());
            _resume = false;
        }

        private void Stop(bool keepPosition)
        {
            _survival?.Stop(keepPosition ? Game.Player.Character : null);
            _survival = null;
        }
    }
}
