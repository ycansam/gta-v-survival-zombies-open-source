using GTA.Native;

namespace UltimoRefugio.Scenario
{
    /// <summary>Apagón y ciudad en silencio; clima del juego sin tocar y sin filtros de color.</summary>
    internal sealed class Atmosphere
    {
        private const float Darkness = 0.6f, LitDarkness = 0.15f, IndoorDark = 0.95f, IndoorTorch = 0.6f, Step = 0.04f;
        private bool _jump, _extra;
        // La librería no los nombra: SET/CLEAR_EXTRA_TCMODIFIER en la base de natives de LCPDFR.
        private const ulong SetExtra = 0x5096FD9CCB49056DUL, ClearExtra = 0x92CCC17A7A2285DAUL;
        // Recién elegido un filtro se enseña a plena fuerza, esté donde esté el jugador.
        private const int PreviewMs = 6000;
        private int _previewUntil;

        public void Preview()
        {
            _previewUntil = GTA.Game.GameTime + PreviewMs;
            _jump = true;
        }
        /// <summary>Filtro elegido para la calle de noche.</summary>
        public NightLook Look { get; set; }
        private string _applied;
        private const ulong BlackoutSparesVehicles = 0xE2B187C0939B3D32UL;
        private float _dark;

        private const string Quiet = "FBI_HEIST_H5_MUTE_AMBIENCE_SCENE";

        /// <summary>Hay una cinemática: sin oscurecer, para que se vea.</summary>
        public bool Cinema { get; set; }

        /// <summary>En la escena hay luz eléctrica (antes del apagón o a cubierto).</summary>
        public bool CinemaLights { get; set; }

        public void Apply(bool lit, bool indoors, bool torch)
        {
            Function.Call((Hash)BlackoutSparesVehicles, false);
            // Dentro siempre está oscuro, sea la hora que sea.
            string chosen = Look != null ? Look.Modifier : "superDARK";
            if (GTA.Game.GameTime < _previewUntil)
            {
                Darken(1f, 1f, chosen);
                return;
            }
            if (Cinema) Darken(0f, 1f, "superDARK");
            else Darken(indoors && !lit ? torch ? IndoorTorch : IndoorDark : !Night.Is ? 0f : lit ? LitDarkness : Darkness,
                indoors ? Step * 4f : Step, indoors ? "superDARK" : chosen);
            Function.Call(Hash.SET_ARTIFICIAL_LIGHTS_STATE, !(Cinema && CinemaLights));
            Function.Call(Hash.SET_AUDIO_FLAG, "PoliceScannerDisabled", true);
            Function.Call(Hash.DISTANT_COP_CAR_SIRENS, false);
            if (!Function.Call<bool>(Hash.IS_AUDIO_SCENE_ACTIVE, Quiet)) Function.Call(Hash.START_AUDIO_SCENE, Quiet);
        }

        // Poco a poco, para que no se note el salto al entrar o salir de la luz.
        /// <summary>El próximo cambio va de golpe: tras un fundido no hay nada que disimular.</summary>
        public void Jump() => _jump = true;

        private void Darken(float target, float step, string modifier)
        {
            if (_jump) step = 1f;
            _jump = false;
            // El segundo filtro no tiene intensidad: solo entra cuando ya está bastante oscuro.
            Second(modifier == Look?.Modifier && target > 0.5f && _dark + step > 0.5f ? Look.Extra : null);
            if (modifier == null) target = 0f;
            _dark = _dark < target ? System.Math.Min(target, _dark + step) : System.Math.Max(target, _dark - step);
            if (_dark <= 0f)
            {
                if (_applied != null) Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER);
                _applied = null;
                return;
            }
            Function.Call(Hash.SET_TIMECYCLE_MODIFIER, modifier);
            Function.Call(Hash.SET_TIMECYCLE_MODIFIER_STRENGTH, _dark);
            _applied = modifier;
        }

        private void Second(string name)
        {
            if (name != null) Function.Call((Hash)SetExtra, name);
            else if (_extra) Function.Call((Hash)ClearExtra);
            _extra = name != null;
        }

        public void Restore()
        {
            Second(null);
            _dark = 0f;
            _applied = null;
            Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER);
            Function.Call(Hash.SET_ARTIFICIAL_LIGHTS_STATE, false);
            Function.Call(Hash.SET_AUDIO_FLAG, "PoliceScannerDisabled", false);
            Function.Call(Hash.STOP_AUDIO_SCENE, Quiet);
        }
    }
}
