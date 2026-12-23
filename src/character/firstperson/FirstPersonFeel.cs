using GTA;
using GTA.Native;

namespace UltimoRefugio.Character.FirstPerson
{
    /// <summary>Sensaciones en primera persona y a pie; fuera de ahí lo deja todo como estaba.</summary>
    internal sealed class FirstPersonFeel
    {
        private const int FirstPersonView = 4;
        private readonly FeelSettings _settings = new FeelSettings();
        private readonly CameraImpact _camera = new CameraImpact();
        private readonly BlowSensor _blows = new BlowSensor();
        private readonly AgileMovement _movement = new AgileMovement();
        private readonly StickRun _run = new StickRun();
        private int _ped;
        private bool _active;

        public void Update(Ped player)
        {
            _settings.Reload();
            if (player.Handle != _ped) { Reset(); _ped = player.Handle; }
            // Correr por defecto vale en cualquier cámara.
            if (!player.IsDead && !player.IsInVehicle()) _run.Apply(player, _settings.RunFrom);
            if (player.IsDead || player.IsInVehicle()
                || Function.Call<int>(Hash.GET_FOLLOW_PED_CAM_VIEW_MODE) != FirstPersonView)
            {
                Reset();
                return;
            }
            _active = true;
            _movement.Apply(player, _settings);
            bool hurt = _blows.Hurt(player);
            bool landed = _blows.Landed(player);
            if (hurt) _camera.Hit("SMALL_EXPLOSION_SHAKE", _settings.Hurt, _settings.Daze);
            else if (landed)
            {
                bool heavy = Heavy(player);
                _camera.Hit("FPS_MELEE_HIT_SHAKE", heavy ? _settings.HeavyHit : _settings.LightHit,
                    heavy ? _settings.Daze * 0.6f : 0f);
            }
            _camera.Update(player.IsSprinting, _settings.Sprint);
        }

        public void Reset()
        {
            if (!_active) return;
            _active = false;
            _camera.Stop();
            _blows.Reset();
            _movement.Restore();
        }

        // Puños y hojas cortas pegan ligero; lo demás que se empuña, pesado.
        private static bool Heavy(Ped player)
        {
            var weapon = player.Weapons.Current.Hash;
            return weapon != WeaponHash.Unarmed && weapon != WeaponHash.Knife && weapon != WeaponHash.Dagger
                && weapon != WeaponHash.SwitchBlade && weapon != WeaponHash.KnuckleDuster
                && weapon != WeaponHash.Bottle && weapon != WeaponHash.Flashlight;
        }
    }
}
