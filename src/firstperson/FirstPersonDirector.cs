using System;
using GTA;
using GTA.Native;
using UltimoRefugio.Bag;

namespace UltimoRefugio.FirstPerson
{
    /// <summary>
    /// Único controlador de la primera persona. La cámara sigue siendo la del juego (cuerpo, ropa, apuntado y
    /// colisiones son suyos); aquí se le suman capas y fuera de primera persona se deja todo como estaba.
    /// </summary>
    internal sealed class FirstPersonDirector
    {
        private const int FirstPersonView = 4;

        private readonly SettingsStore _store = new SettingsStore();
        private readonly BodyReader _reader = new BodyReader();
        private readonly BodyRhythm _rhythm = new BodyRhythm();
        private readonly PitchChannel _pitch = new PitchChannel();
        private readonly CameraShaker _shaker = new CameraShaker();
        private readonly BlowSensor _blows = new BlowSensor();
        private readonly VehicleFeel _vehicle = new VehicleFeel();
        private readonly MovementStyle _movement = new MovementStyle();
        private readonly UseGesture _gesture = new UseGesture();
        private readonly BodyAudio _audio = new BodyAudio();
        private int _ped;
        private bool _active;

        public FirstPersonDirector() => Menu = new FirstPersonMenu(_store);

        public FirstPersonMenu Menu { get; }

        private FirstPersonSettings Settings => _store.Values;

        public void Update(Ped player, Vitals vitals)
        {
            _store.Reload();
            if (player.Handle != _ped) { Reset(); _reader.Reset(); _ped = player.Handle; }
            if (!Settings.Enabled || player.IsDead || !InFirstPerson(player))
            {
                Reset();
                return;
            }
            _active = true;
            float seconds = Math.Min(Game.LastFrameTime, 0.1f);
            var body = _reader.Read(player, vitals, seconds);
            _gesture.Update();
            TorchBeam.Style = BeamStyle.Of(Settings.TorchMount, Settings.TorchTone, Settings.TorchPower, Settings.Smoothing);
            if (player.IsInVehicle()) Ride(player, body, seconds);
            else Walk(player, body, seconds);
        }

        /// <summary>Se ha usado algo del inventario: se ven las manos haciéndolo.</summary>
        public void Gesture(UseKind kind)
        {
            if (_active && Settings.Gestures) _gesture.Start(Game.Player.Character, kind);
        }

        public void Reset()
        {
            if (!_active) return;
            _active = false;
            _pitch.Release();
            _shaker.Stop();
            _rhythm.Reset();
            _vehicle.Reset();
            _blows.Reset();
            _movement.Restore();
            _gesture.Stop();
            _audio.Stop();
            TorchBeam.Style = null;
        }

        private void Walk(Ped player, BodyState body, float seconds)
        {
            _vehicle.Reset();
            _movement.Apply(player, body, Settings);
            float offset = _rhythm.Update(body, Settings, seconds);
            if (body.Busy) _pitch.Release();
            else _pitch.Set(offset);

            var (sway, kick) = WeaponFeel.Of(player);
            bool hurt = _blows.Hurt(player), landed = _blows.Landed(player);
            if (hurt) _shaker.Impact("SMALL_EXPLOSION_SHAKE", Settings.Hurt * Settings.Shakes, Settings.Daze * Settings.Injury);
            else if (landed)
            {
                bool heavy = sway >= 0.1f;
                _shaker.Impact("FPS_MELEE_HIT_SHAKE", (heavy ? Settings.HeavyHit : Settings.LightHit) * Settings.Shakes,
                    heavy ? Settings.Daze * 0.6f * Settings.Shakes : 0f);
            }
            // Con las miras no se añade nada a la cámara: la puntería queda como en el juego.
            else if (body.Shooting && !body.Aiming) _shaker.Impact("JOLT_SHAKE", kick * Settings.Shakes);

            // Herido o sin aliento tiembla más; al apuntar se asienta hasta quedar quieto.
            float strain = 1f + body.Exertion + (body.Injured ? 1.5f * Settings.Injury : 0f) + (body.Starved ? 0.4f : 0f);
            float hands = sway * Settings.Sway * strain;
            float wounds = body.Injured ? 0.25f * Settings.Injury : 0f;
            _shaker.Update("HAND_SHAKE", body.Busy || body.Aiming ? 0f : Math.Max(hands, wounds), Settings.Smoothing, seconds);
            _audio.Update(body, Settings, _rhythm.Step);
        }

        private void Ride(Ped player, BodyState body, float seconds)
        {
            _movement.Restore();
            _rhythm.Reset();
            _blows.Reset();
            _gesture.Stop();
            var car = player.CurrentVehicle;
            _pitch.Set(_vehicle.Update(car, Settings, seconds));
            if (_blows.Hurt(player)) _shaker.Impact("SMALL_EXPLOSION_SHAKE", Settings.Hurt * Settings.Shakes);
            _shaker.Update("ROAD_VIBRATION_SHAKE", _vehicle.Vibration, Settings.Smoothing, seconds);
            body.Gait = Gait.Still;
            _audio.Update(body, Settings, false);
        }

        private static bool InFirstPerson(Ped player) => Function.Call<int>(player.IsInVehicle()
            ? Hash.GET_FOLLOW_VEHICLE_CAM_VIEW_MODE : Hash.GET_FOLLOW_PED_CAM_VIEW_MODE) == FirstPersonView;
    }
}
