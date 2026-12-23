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

        public static void Draw(Ped player)
        {
            Reload();
            bool aiming = Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING, Game.Player);
            // Apuntando con la luz del arma encendida ya alumbra la original: no se suma otra.
            if (aiming && Function.Call<bool>(Hash.IS_FLASH_LIGHT_ON, player)) return;
            var beam = aiming ? GameplayCamera.Direction : player.ForwardVector - new Vector3(0f, 0f, 0.12f);
            var from = player.Position + player.ForwardVector * 0.4f + new Vector3(0f, 0f, 0.45f);
            Function.Call(Hash.DRAW_SPOT_LIGHT, from.X, from.Y, from.Z, beam.X, beam.Y, beam.Z,
                235, 240, 255, _range, _brightness, 0f, _width, _falloff);
        }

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
