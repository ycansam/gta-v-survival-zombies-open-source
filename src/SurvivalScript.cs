using UltimoRefugio.Actions;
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
        // Se crean en el constructor, con teclas.ini ya leído.
        private readonly UltimoRefugio.Vehicles.KeyHold _claimHold, _dogHold;
        private readonly Actions.KeyGate _keys = new Actions.KeyGate();
        private readonly GameMenu _menu = new GameMenu();
        private readonly DeathSequence _death = new DeathSequence();
        private readonly UltimoRefugio.Character.FirstPerson.FirstPersonFeel _feel = new UltimoRefugio.Character.FirstPerson.FirstPersonFeel();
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
        private UltimoRefugio.Campaign.ResumeMark _mission;
        private UltimoRefugio.Resources.ReviveNeeds _reviveNeeds;
        private readonly UltimoRefugio.Resources.StarvationDeaths _starvation;
        private int _graceUntil;

        private readonly Scenario.MissionLock _missions;

        public SurvivalScript()
        {
            UltimoRefugio.Diagnostics.Switches.Load(Path.Combine(BaseDirectory, "UltimoRefugio"));
            foreach (var problem in Controls.Read(Path.Combine(BaseDirectory, "UltimoRefugio")))
                UltimoRefugio.Diagnostics.Breadcrumb.Step("teclas.ini: " + problem);
            UltimoRefugio.Ui.UiKit.ReadSettings(Path.Combine(BaseDirectory, "UltimoRefugio"));
            _claimHold = new UltimoRefugio.Vehicles.KeyHold(Controls.ClaimCar, 1500);
            _dogHold = new UltimoRefugio.Vehicles.KeyHold(Controls.DogCall, 1500);
            UltimoRefugio.Diagnostics.Breadcrumb.Step("interruptores: " + UltimoRefugio.Diagnostics.Switches.Summary());
            _missions = new Scenario.MissionLock(Path.Combine(BaseDirectory, "UltimoRefugio", "misiones.txt"));
            // Menú principal: al abrir el juego; en una recarga solo con menu_al_recargar=1 en interruptores.txt; menu_principal=0 lo quita.
            bool first = SessionMarker.FirstRun(Path.Combine(BaseDirectory, "UltimoRefugio", "sesion.txt"));
            bool menu = UltimoRefugio.Diagnostics.Switches.On("menu_principal")
                && (first || UltimoRefugio.Diagnostics.Switches.Opt("menu_al_recargar"));
            _startup = new StartupFlow(new SaveSlots(BaseDirectory), menu);
            _starvation = new UltimoRefugio.Resources.StarvationDeaths(
                Path.Combine(BaseDirectory, "UltimoRefugio", "muertes_hambre.txt"), NeedsSettings.StarvationDeaths,
                TimeSpan.FromMinutes(NeedsSettings.StarvationWindowMinutes));
            UltimoRefugio.Ui.UiModal.Register(() =>
            {
                var flags = _survival != null ? _survival.Flags() : default(Actions.StateFlags);
                flags.Menu = _menu.IsOpen;
                flags.Dead = _death.Active;
                return flags;
            });
            Tick += OnTick;
            KeyDown += OnKeyDown;
            KeyUp += (s, e) => _keys.Release((int)e.KeyCode);
            // Recarga en vivo: se guarda dónde está el jugador y no se le cambia el cuerpo,
            // porque al abortar ya no se puede esperar a que cargue un modelo.
            Aborted += (s, e) =>
            {
                _feel.Reset();
                // A media pantalla de muerte no se guarda: se carga la partida anterior.
                if (_death.Active) { CancelDeath(); Respawn.Release(); return; }
                Respawn.Release();
                _survival?.Stop(Game.Player.Character.IsAlive && Game.Player.CanControlCharacter
                    ? Game.Player.Character : null, false, true);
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
            _death.End();
            _feel.Reset();
            Respawn.Release();
            var broken = _survival;
            _survival = null;
            _startup.Close();
            GTA.UI.Screen.FadeIn(500);
            GTA.UI.Notification.Show("~r~Último Refugio ha fallado y se ha detenido sin guardar.");
            broken?.Discard();
        }

        private readonly UltimoRefugio.Ui.KillFlash _killFlash = new UltimoRefugio.Ui.KillFlash();

        private void Run()
        {
            var player = Game.Player.Character;
            UltimoRefugio.Ui.UiKit.Frame();
            // Con la pantalla de muerte en marcha no se atiende nada más.
            if (_death.Active)
            {
                Respawn.Hold();
                if (_death.Update()) AfterDeath();
                return;
            }
            _missions.Update(player);
            if (player.IsDead)
            {
                if (_survival != null) Die();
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
                _survival.Kept = () => _startup.Slots.Keep();
                _survival.Start(player, _resume, _died ? _deathAt : (GTA.Math.Vector3?)null, _mission, _reviveNeeds);
                if (_died) Tell(_reviveNeeds);
                _reviveNeeds = UltimoRefugio.Resources.ReviveNeeds.Floor;
                _mission = null;
                // Unos segundos para reaccionar tras volver.
                if (_died) _graceUntil = Game.GameTime + GraceMs;
                _died = false;
                _resume = false;
                if (Game.Player.Money < _moneyAtDeath) Game.Player.Money = _moneyAtDeath;
                _moneyAtDeath = 0;
            }
            Respawn.Hold();
            PlayerSilence.Apply(Game.Player.Character);
            if (_survival.Downed())
            {
                Die();
                return;
            }
            _keys.Sweep(key => Game.IsKeyPressed((Keys)key));
            UltimoRefugio.Ui.InteractInput.Frame();
            UltimoRefugio.Ui.InteractionArbiter.Frame();
            UltimoRefugio.Ui.UiModal.Frame();
            UltimoRefugio.Ui.UiModal.Block();
            UltimoRefugio.Ui.KeyShield.Frame(player);
            _killFlash.Update(Game.Player.Character);
            UltimoRefugio.Ui.Pointer.Frame(_survival != null && !_survival.UiBlocked);
            _survival.Update(Game.Player.Character);
            player = Game.Player.Character;
            if (_survival.Creating) return;
            // Pantalla de carga del mod: sin interfaz y sin entrada.
            if (_survival.UiBlocked)
            {
                _survival.CloseUi();
                _menu.Close();
                return;
            }
            _feel.Update(player);
            // La cruceta navega la mochila: ahí no puede abrir además el menú.
            UltimoRefugio.Ui.SaveIndicator.Draw();
            _menu.RidingOwnCar = _survival.IsOwnCar(player.CurrentVehicle);
            _menu.HasOwnCar = _survival.HasOwnCar;
            var choice = _survival.ModalOpen || !_menu.IsOpen && UltimoRefugio.Ui.UiModal.Active ? MenuChoice.None : _menu.Update();
            // Con el menú o una conversación abiertos nadie puede hacerte daño.
            _survival.Bag.Update(player);
            _survival.Loot.Update(player);
            _survival.Corpse.Update(player);
            _survival.Storage.Update(player);
            _survival.Journal.Update();
            bool busy = _menu.IsOpen || _survival.ModalOpen;
            busy |= Game.GameTime < _graceUntil || _survival.Stressing;
            if (player.IsInvincible != busy) player.IsInvincible = busy;
            if (_survival.Talking) return;
            if (!_menu.IsOpen && !_survival.ModalOpen && !UltimoRefugio.Ui.UiModal.Active) UltimoRefugio.Character.FreeHands.Apply(player);
            if (choice == MenuChoice.Save) _survival.SaveGame(player, true, true);
            else if (choice == MenuChoice.Load) ChooseSave();
            else if (choice == MenuChoice.NewGame) NewGame();
            else if (choice == MenuChoice.Bag) _survival.Bag.Toggle();
            else if (choice == MenuChoice.Journal) _survival.Journal.Toggle();
            else if (choice == MenuChoice.Music) UltimoRefugio.Audio.Soundtrack.Toggle();
            else if (choice == MenuChoice.PersonalCar) _survival.ClaimCar(player);
            else if (choice == MenuChoice.ReleaseCar) _survival.ReleaseCar();
            else if (choice == MenuChoice.DogToRefuge) _survival.SendDogToRefuge(player);
            else if (choice == MenuChoice.LeaveInterior) _survival.LeaveInterior(player);
            else if (choice == MenuChoice.SkipObjective) _survival.SkipObjective();
            else if (choice == MenuChoice.Limits) _survival.ToggleLimitsPanel();
            else if (choice == MenuChoice.Stress) _survival.ToggleStress(player);
            if (_survival == null || UltimoRefugio.Ui.UiModal.Active) return;
            UltimoRefugio.Ui.ControlsStrip.Draw(player);
            bool pad = UltimoRefugio.Ui.InputGlyphs.Pad;
            var claim = UltimoRefugio.Ui.UiModal.Allows(ActionId.ClaimCar) ? _survival.ClaimableVehicle(player) : null;
            // Un solo accionable a la vez (InteractionArbiter): solo el ganador dibuja su aviso y lee la entrada.
            bool claimWins = claim != null && UltimoRefugio.Ui.InteractionArbiter.Claim("hacer_mio", UltimoRefugio.Ui.InteractionArbiter.Vehicle, claim.Position.DistanceTo(player.Position));
            if (claim != null && !UltimoRefugio.Vehicles.VehicleCondition.IsWorking(claim, out _))
            {
                if (claimWins) UltimoRefugio.Ui.WorldPrompt.Show("Está roto: repáralo primero", player.Position + new GTA.Math.Vector3(0f, 0f, 1.9f));
                claim = null;
            }
            else if (!claimWins) claim = null;
            // Junto al perro del refugio, mantener lo llama a él (tiene prioridad sobre fijar o mejorar el refugio).
            bool dogCan = UltimoRefugio.Ui.UiModal.Allows(ActionId.DogCall) && _survival.DogCallable(player);
            bool dogCall = claim == null && dogCan && UltimoRefugio.Ui.InteractionArbiter.Claim("perro", UltimoRefugio.Ui.InteractionArbiter.Vehicle - 1, 0f);
            string hold = claim != null ? (_survival.HasOwnCar ? "para cambiar tu vehículo por este" : "para hacer tuyo este vehículo") : dogCall ? null : pad && UltimoRefugio.Ui.UiModal.Allows(ActionId.PlaceRefuge) ? _survival.RefugeHoldText(player) : null;
            if (claim == null && !dogCall && hold != null
                && !UltimoRefugio.Ui.InteractionArbiter.Claim("refugio", UltimoRefugio.Ui.InteractionArbiter.RefugePoint, 0f)) hold = null;
            var action = _pad.Read(claim != null ? PadAction.ClaimCar : dogCall ? PadAction.DogCall : hold != null ? PadAction.Refuge : PadAction.None);
            bool keyDog = _dogHold.Read(dogCall && !pad);
            if (!dogCan || dogCall || !UltimoRefugio.Ui.InteractionArbiter.Enabled)
                _survival.DrawDogPrompt(player, pad ? _pad.Progress : _dogHold.Progress, pad ? null : Controls.Name(Controls.DogCall));
            if (keyDog || action == PadAction.DogCall) _survival.CallDog();
            bool keyClaim = _claimHold.Read(claim != null && !pad);
            if (hold != null)
                UltimoRefugio.Ui.WorldPrompt.Show(hold, player.Position + new GTA.Math.Vector3(0f, 0f, 1.9f),
                    pad ? _pad.Progress : _claimHold.Progress, pad ? null : Controls.Name(Controls.ClaimCar));
            _survival.DrawRefugePoints(player, hold != null && claim == null ? (pad ? _pad.Progress : _claimHold.Progress) : 0f);
            if (!pad && claim == null && !dogCall) _survival.DrawKeyboardRefugePrompt(player);
            _survival.DrawRefugeCost(claim == null && pad && hold != null && _pad.Progress > 0f);
            if (keyClaim && claim != null) _survival.ClaimNearby(claim);
            if (action == PadAction.Interact) { if (CanInteract) _survival.Interact(player); }
            else if (action == PadAction.Refuge) _survival.HoldRefuge(player);
            else if (action == PadAction.ClaimCar && claim != null) _survival.ClaimNearby(claim);
            else if (Game.LastInputMethod == InputMethod.GamePad
                && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Controls.PadBag)) _survival.Bag.Toggle();
            if (Game.LastInputMethod == InputMethod.GamePad && !UltimoRefugio.Ui.UiModal.Active && UltimoRefugio.Bag.Torch.Available
                && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Controls.PadFlashlight)) UltimoRefugio.Bag.Torch.Toggle();
        }

        // Con una tarea en marcha actuar siempre vale (la cancela); si no, manda el árbitro de accionables.
        private bool CanInteract => StateTable.IsLongAction(UltimoRefugio.Ui.UiModal.State)
            || UltimoRefugio.Ui.InteractionArbiter.Allows(Survival.InteractId);

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (!Controls.Bindings.TryAction(e.KeyCode, out var action)) return;
            // Mantener una tecla no repite la acción.
            if (!_keys.Press((int)e.KeyCode, action.Repeats)) return;
            var id = action.Id;
            if (id == ActionId.Toggle)
            {
                _disabled = !_disabled;
                if (_disabled)
                {
                    if (_death.Active) CancelDeath();
                    _startup.Close();
                    Respawn.Release();
                    Stop(true);
                }
                return;
            }
            if (_disabled || _death.Active || _survival == null) return;
            // Recién cerrado un panel, la pulsación que lo cerró no hace nada más.
            if (UltimoRefugio.Ui.UiModal.Active && !UltimoRefugio.Ui.UiModal.Open) return;
            if (!UltimoRefugio.Ui.UiModal.Allows(id)) return;
            var player = Game.Player.Character;
            switch (id)
            {
                case ActionId.Menu: _menu.Toggle(); break;
                case ActionId.Journal: _survival.Journal.Toggle(); break;
                case ActionId.Backpack: _survival.Bag.Toggle(); break;
                case ActionId.NightFilter: _survival.NextNightLook(); break;
                case ActionId.DayNight:
                    bool night = World.CurrentTimeOfDay.Hours >= 21 || World.CurrentTimeOfDay.Hours < 6;
                    GTA.Native.Function.Call(GTA.Native.Hash.SET_CLOCK_TIME, night ? 12 : 23, 0, 0);
                    UltimoRefugio.Ui.Notices.Status(night ? "Día" : "Noche");
                    break;
                case ActionId.Decor:
                    UltimoRefugio.Ui.Notices.Status(e.Shift ? _survival.Decor.Reprobe() : e.Control ? _survival.Decor.Capture(player.Position) : _survival.Decor.Cycle());
                    break;
                case ActionId.Debug: _survival.DebugMap.Toggle(); break;
                case ActionId.Repair: _survival.RepairVehicle(player); break;
                case ActionId.Engine: if (player.IsInVehicle()) _survival.ToggleEngine(player); break;
                case ActionId.Headlights: _survival.Headlights.Toggle(player); break;
                case ActionId.Flashlight: UltimoRefugio.Bag.Torch.Toggle(); break;
                case ActionId.Music: UltimoRefugio.Audio.Soundtrack.Toggle(); break;
                case ActionId.TestGate: _survival.TestGate(player, e.Shift); break;
                case ActionId.RaiseTents:
                case ActionId.LowerTents:
                    UltimoRefugio.Ui.Notices.Status(PropKeeper.Nudge(player.Position, id == ActionId.RaiseTents ? 0.1f : -0.1f));
                    break;
                // Cargar: se descarta lo jugado y se arranca de nuevo desde el archivo.
                case ActionId.Load: Reload(); break;
                case ActionId.Save: _survival.SaveGame(player, true, true); break;
                case ActionId.Interact: if (CanInteract) _survival.Interact(player); break;
                case ActionId.PlaceRefuge: if (UltimoRefugio.Ui.InteractionArbiter.Allows("refugio")) _survival.PlaceRefuge(player); break;
                case ActionId.UpgradeRefuge: if (UltimoRefugio.Ui.InteractionArbiter.Allows("refugio")) _survival.UpgradeRefuge(player); break;
                // ClaimCar y DogCall son de mantener y DogLook lo sondea el perro.
            }
        }

        private void Die()
        {
            _feel.Reset();
            _survival.CloseUi();
            _menu.Close();
            _death.Begin();
        }

        private GTA.Math.Vector3 _deathAt;

        // Ya en negro: se carga la partida y, al de la historia, además se le levanta.
        private void AfterDeath()
        {
            var player = Game.Player.Character;
            bool dead = player.IsDead;
            _deathAt = player.Position;
            _mission = _survival?.MissionMark;
            if (_survival?.Starving == true) _reviveNeeds = _starvation.Register(DateTime.UtcNow);
            Reload(true);
            if (dead)
            {
                _moneyAtDeath = Game.Player.Money;
                Respawn.Revive(player);
            }
            _revived = true;
            _died = true;
        }

        // Cortada a medias (recarga o apagado del mod): se descarta sin escribir.
        private void CancelDeath()
        {
            _death.End();
            _survival?.Discard(false, true);
            _survival = null;
            _resume = true;
            GTA.UI.Screen.FadeIn(500);
        }

        // Se descarta lo jugado sin escribir y se arranca de nuevo desde el archivo.
        private void Reload(bool died = false)
        {
            if (_survival == null) return;
            // Fuera del coche antes de descartar: si no, se queda en el mundo y la partida cargada trae otro.
            _feel.Reset();
            var ped = Game.Player.Character;
            if (ped.IsInVehicle()) ped.Task.ClearAllImmediately();
            _menu.Close();
            _survival.Discard(true, died);
            _survival = null;
            _resume = true;
        }

        // Cargar desde el menú: se descarta lo jugado y se elige entre las partidas guardadas.
        private void ChooseSave()
        {
            Reload();
            if (_survival == null) _startup.Reopen();
        }

        private void Tell(UltimoRefugio.Resources.ReviveNeeds revive)
        {
            if (revive == UltimoRefugio.Resources.ReviveNeeds.Saved)
                UltimoRefugio.Ui.Notices.Warn($"Muerte por hambre o sed {_starvation.Count} de {NeedsSettings.StarvationDeaths}: vuelves como guardaste.");
            else if (revive == UltimoRefugio.Resources.ReviveNeeds.Full)
                UltimoRefugio.Ui.Notices.Info("Demasiadas muertes seguidas: recuperas el hambre y la sed.");
        }

        // La partida activa es la del menú principal (guardados/slotN.save).
        private string SavePath => _startup.Slots.ActivePath;

        // La partida anterior queda en su hueco; la nueva empieza en otro, con su mundo aparte.
        private void NewGame()
        {
            _feel.Reset();
            _survival.Discard();
            _survival = null;
            _startup.Slots.Activate(_startup.Slots.Create());
            _resume = false;
        }

        private void Stop(bool keepPosition)
        {
            _feel.Reset();
            _menu.Close();
            _survival?.Stop(keepPosition ? Game.Player.Character : null);
            _survival = null;
        }
    }
}
