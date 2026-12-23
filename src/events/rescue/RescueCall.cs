using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events.Rescue
{
    /// <summary>Llamadas de socorro cada cierto tiempo: alguien espera de verdad en el sitio marcado.</summary>
    internal sealed class RescueCall
    {
        private const int IntervalMs = 420000, DurationSec = 240, RetryMs = 500, GiveUpMs = 15000;
        private const float SpawnRange = 150f, NearRange = 40f, TalkRange = 3f, TooFar = 150f,
            ArriveRange = 25f, SurvivorArrive = 30f;

        private readonly RescueSurvivor _survivor;
        private readonly RescueShelters _shelters;
        private readonly RescueRewards _rewards;
        private readonly RescueEscort _escort = new RescueEscort();
        private readonly RescueDialog _dialog = new RescueDialog();
        private RescueState _state = new RescueState();
        private Blip _blip;
        private int _next, _ends, _retry, _failingSince;

        /// <summary>Ha cambiado algo que hay que guardar.</summary>
        public event System.Action Changed;

        public RescueCall(RescueSurvivor survivor, RescueShelters shelters, RescueRewards rewards)
        {
            _survivor = survivor;
            _shelters = shelters;
            _rewards = rewards;
        }

        /// <summary>Hay una llamada en marcha.</summary>
        public bool Active => _state.Phase != RescuePhase.None;

        public bool DialogOpen => _dialog.IsOpen;

        /// <summary>Quien va con el jugador y pueden atacar los infectados.</summary>
        public IEnumerable<Ped> Peds => _state.Phase == RescuePhase.Escorting && _survivor.Ped != null
            ? new[] { _survivor.Ped } : Enumerable.Empty<Ped>();

        public string Detail
        {
            get
            {
                if (_state.Phase == RescuePhase.Escorting) return "Lleva al superviviente a " + _state.Shelter;
                int left = SecondsLeft;
                return "Ve al punto rojo del mapa · quedan " + left / 60 + ":" + (left % 60).ToString("00");
            }
        }

        private int SecondsLeft => System.Math.Max(0, _ends - Game.GameTime) / 1000;

        public string SaveLine
        {
            get
            {
                if (_state.Phase == RescuePhase.Calling) _state.Seconds = SecondsLeft;
                var ped = _survivor.Ped;
                if (Active && ped != null && ped.Exists()) _state.Place = ped.Position;
                return "socorro=" + _state.Write();
            }
        }

        public void Restore(IEnumerable<string> entries)
        {
            var saved = entries.Select(RescueState.Read).FirstOrDefault(s => s != null);
            if (saved == null) return;
            _state = saved;
            _ends = Game.GameTime + saved.Seconds * 1000;
            Mark();
        }

        public void Update(Ped player)
        {
            if (player.IsDead) return;
            _survivor.TickLeaving(player);
            if (_next == 0) _next = Game.GameTime + IntervalMs / 2;
            if (_state.Phase == RescuePhase.None)
            {
                if (Game.GameTime >= _next) Begin(player);
                return;
            }
            var ped = _survivor.Ped;
            if (ped != null && !ped.Exists()) { _survivor.Detach(); ped = null; }
            if (ped != null && ped.IsDead) { Fail("El superviviente ha muerto."); return; }
            if (_state.Phase == RescuePhase.Calling) Wait(player, ped);
            else Escort(player, ped);
        }

        /// <summary>Procesa y dibuja el desplegable; cada fotograma.</summary>
        public void Frame(Ped player)
        {
            var choice = _dialog.Update(player);
            if (choice == RescueChoice.None || _state.Phase != RescuePhase.Calling || _survivor.Ped == null) return;
            if (choice == RescueChoice.Escort) StartEscort(player);
            else
            {
                _rewards.Robbed(player);
                _survivor.Release(player, true);
                End();
            }
        }

        public (string Text, Vector3 At) Prompt(Ped player) => CanTalk(player)
            ? ("Pulsa ~INPUT_CONTEXT~ para atender al superviviente", _survivor.Ped.Position + new Vector3(0f, 0f, 1.1f))
            : (null, Vector3.Zero);

        public bool Use(Ped player)
        {
            if (!CanTalk(player)) return false;
            _dialog.Open(_survivor.Ped, _shelters.Pick(_survivor.Ped.Position)?.Name);
            return true;
        }

        public void CloseDialog() => _dialog.Close();

        /// <summary>Retira todo del mundo; lo guardado no se toca.</summary>
        public void Clear()
        {
            _dialog.Close();
            _survivor.Clear();
            Unmark();
            _state = new RescueState();
        }

        private bool CanTalk(Ped player) => _state.Phase == RescuePhase.Calling && !player.IsInVehicle()
            && _survivor.Ped is Ped ped && ped.Exists() && !ped.IsDead && ped.Position.DistanceTo(player.Position) < TalkRange;

        private void Begin(Ped player)
        {
            if (!Spawn.Road(Spawn.Around(player.Position, 150f, 350f), out var place, out _)) return;
            _state = new RescueState { Phase = RescuePhase.Calling, Place = place };
            _ends = Game.GameTime + DurationSec * 1000;
            _failingSince = 0;
            Mark();
            UltimoRefugio.Ui.Notices.Warn("Radio: alguien pide ayuda. Mira el mapa.");
            Changed?.Invoke();
        }

        private void Wait(Ped player, Ped ped)
        {
            float distance = player.Position.DistanceTo2D(_state.Place);
            // Quien ya está allí no pierde la llamada porque se acabe el tiempo.
            if (Game.GameTime >= _ends && distance > NearRange)
            {
                Fail("Ya no responde nadie.");
                return;
            }
            if (ped != null) { _survivor.Waiting(true); return; }
            if (distance > SpawnRange) { _failingSince = 0; return; }
            Create(_state.Place, distance < NearRange);
        }

        private void Escort(Ped player, Ped ped)
        {
            if (ped == null)
            {
                // Tras cargar (o si el juego lo retira) vuelve junto al jugador.
                Create(Spawn.Around(player.Position, 3f, 6f), !player.IsInVehicle());
                if (_survivor.Ped != null) _escort.Reset();
                return;
            }
            _survivor.Waiting(false);
            if (ped.Position.DistanceTo(player.Position) > TooFar && !Scenario.Indoors.Is(player))
            {
                Fail("Has dejado atrás al superviviente.");
                return;
            }
            if (player.Position.DistanceTo2D(_state.Destination) < ArriveRange
                && ped.Position.DistanceTo2D(_state.Destination) < SurvivorArrive)
            {
                _rewards.Delivered(player);
                _survivor.Release(player, false);
                End();
                return;
            }
            _escort.Update(player, ped);
        }

        // Reintenta; si con la zona ya cargada no hay forma, se retira el aviso en vez de dejar un sitio vacío.
        private void Create(Vector3 near, bool loaded)
        {
            if (Game.GameTime < _retry) return;
            _retry = Game.GameTime + RetryMs;
            if (_survivor.TryCreate(near)) { _failingSince = 0; return; }
            if (!loaded) { _failingSince = 0; return; }
            if (_failingSince == 0) _failingSince = Game.GameTime;
            else if (Game.GameTime - _failingSince > GiveUpMs)
            {
                UltimoRefugio.Ui.Notices.Info("Se ha cortado la señal: la llamada de socorro se anula.");
                End();
            }
        }

        private void StartEscort(Ped player)
        {
            var shelter = _shelters.Pick(_survivor.Ped.Position);
            if (shelter == null) return;
            _state.Phase = RescuePhase.Escorting;
            _state.Destination = shelter.Value.At;
            _state.Shelter = shelter.Value.Name;
            _escort.Reset();
            _survivor.Waiting(false);
            Mark();
            UltimoRefugio.Ui.Notices.Info("Lleva al superviviente a " + _state.Shelter + ". Está marcado en el mapa.");
            Changed?.Invoke();
        }

        private void Fail(string reason)
        {
            _rewards.Lost();
            UltimoRefugio.Ui.Notices.Warn(reason);
            if (_survivor.Ped != null) _survivor.Release(Game.Player.Character, false);
            End();
        }

        private void End()
        {
            _dialog.Close();
            _survivor.Detach();
            Unmark();
            _state = new RescueState();
            _next = Game.GameTime + IntervalMs;
            Changed?.Invoke();
        }

        private void Mark()
        {
            Unmark();
            bool escorting = _state.Phase == RescuePhase.Escorting;
            _blip = World.CreateBlip(escorting ? _state.Destination : _state.Place);
            _blip.Color = escorting ? BlipColor.Green : BlipColor.Red;
            _blip.Name = escorting ? "Llevar al superviviente" : "Llamada de socorro";
            if (escorting) _blip.ShowRoute = true;
            else _blip.IsFlashing = true;
        }

        private void Unmark()
        {
            if (_blip != null && _blip.Exists()) _blip.Delete();
            _blip = null;
        }
    }
}
