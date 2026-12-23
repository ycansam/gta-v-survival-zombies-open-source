using System;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Bag
{
    /// <summary>Haz de la linterna: suave y ancho. Se ajusta en caliente con linterna.txt.</summary>
    internal static class TorchBeam
    {
        private const string Defaults =
            "// Haz de la linterna. Se aplica al guardar el archivo.\r\n" +
            "alcance=30\r\nbrillo=2\r\nancho=28\r\nsuavidad=12\r\n";

        private static float _range = 30f, _brightness = 2f, _width = 28f, _falloff = 12f;
        private static DateTime _stamp;
        private static int _nextRead;

        private const int HeadBone = 31086, HandBone = 28422, ShadowId = 7, FadeMs = 180;
        private static float _fade;
        private static int _drawnAt;
        private static Vector3 _aim;

        /// <summary>Lo pone la primera persona; null = haz de siempre (tercera persona).</summary>
        public static BeamStyle? Style { get; set; }

        public static void Draw(Ped player, bool on)
        {
            if (Style == null) { _fade = 0f; if (!on) return; }
            Reload();
            bool aiming = Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING, Game.Player);
            // Apuntando con la luz del arma encendida ya alumbra la original: no se suma otra.
            if (aiming && Function.Call<bool>(Hash.IS_FLASH_LIGHT_ON, player)) return;
            if (Style is BeamStyle style) Mounted(player, style, on);
            else
            {
                var beam = aiming ? GameplayCamera.Direction : player.ForwardVector - new Vector3(0f, 0f, 0.12f);
                var from = player.Position + player.ForwardVector * 0.4f + new Vector3(0f, 0f, 0.45f);
                Function.Call(Hash.DRAW_SPOT_LIGHT, from.X, from.Y, from.Z, beam.X, beam.Y, beam.Z,
                    235, 240, 255, _range, _brightness, 0f, _width, _falloff);
            }
        }

        // Sigue a la vista con un retraso según dónde va, se enciende y apaga en rampa y las paredes le hacen sombra.
        private static void Mounted(Ped player, BeamStyle style, bool on)
        {
            float seconds = Math.Min(Game.LastFrameTime, 0.1f);
            bool fresh = Game.GameTime - _drawnAt > 500;
            _drawnAt = Game.GameTime;
            _fade = Math.Max(0f, Math.Min(1f, _fade + (on ? 1f : -1f) * seconds * 1000f / FadeMs));
            if (_fade <= 0f) return;
            var look = GameplayCamera.Direction;
            float speed = (style.Mount == 0 ? 30f : 12f) * (1f - 0.6f * style.Smoothing);
            _aim = fresh || _aim == Vector3.Zero ? look : (_aim + (look - _aim) * Math.Min(1f, seconds * speed)).Normalized;
            var from = style.Mount == 0 ? Bone(player, HeadBone) + _aim * 0.2f + new Vector3(0f, 0f, 0.1f)
                : style.Mount == 1 ? Bone(player, HandBone) + _aim * 0.25f
                : player.Position + player.ForwardVector * 0.4f + new Vector3(0f, 0f, 0.45f);
            Function.Call(Hash.DRAW_SHADOWED_SPOT_LIGHT, from.X, from.Y, from.Z, _aim.X, _aim.Y, _aim.Z,
                style.Red, style.Green, style.Blue, _range, _brightness * style.Power * _fade, 0f, _width, _falloff, ShadowId);
        }

        private static Vector3 Bone(Ped player, int bone) =>
            Function.Call<Vector3>(Hash.GET_PED_BONE_COORDS, player, bone, 0f, 0f, 0f);

        private static void Reload()
        {
            if (Game.GameTime < _nextRead) return;
            _nextRead = Game.GameTime + 1000;
            try
            {
                string file = Path.Combine(Switches.Folder, "linterna.txt");
                if (!File.Exists(file)) File.WriteAllText(file, Defaults);
                var stamp = File.GetLastWriteTimeUtc(file);
                if (stamp == _stamp) return;
                _stamp = stamp;
                foreach (var line in File.ReadAllLines(file))
                {
                    var parts = line.Split('=');
                    if (parts.Length != 2 || !float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) continue;
                    switch (parts[0].Trim())
                    {
                        case "alcance": _range = value; break;
                        case "brillo": _brightness = value; break;
                        case "ancho": _width = value; break;
                        case "suavidad": _falloff = value; break;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
