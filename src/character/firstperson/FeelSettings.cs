using System;
using System.Globalization;
using System.IO;
using GTA;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Character.FirstPerson
{
    /// <summary>Ajustes de primera-persona.txt, releídos en caliente. En las intensidades, 0 = apagado.</summary>
    internal sealed class FeelSettings
    {
        private const string Defaults =
            "# Primera persona. Se relee cada segundo. 0 = apagado.\r\n" +
            "golpe_ligero=0.35\r\ngolpe_pesado=0.8\r\nrecibir=0.5\r\nmareo=0.5\r\nesprint=0.2\r\n" +
            "# Ritmo de las piernas (1 a 1.15) y velocidad de esprint (1 a 1.49).\r\n" +
            "velocidad=1.08\r\nvelocidad_esprint=1.12\r\n" +
            "# Inclinación del joystick (0 a 1) desde la que se corre en vez de caminar.\r\n" +
            "correr_desde=0.95\r\n" +
            "# Forma de andar (solo personaje masculino); andar=0 deja la del juego.\r\n" +
            "andar=move_m@brave\r\n";

        public float LightHit = 0.35f, HeavyHit = 0.8f, Hurt = 0.5f, Daze = 0.5f, Sprint = 0.2f;
        public float MoveRate = 1.08f, SprintRate = 1.12f;
        public float RunFrom = 0.95f;
        public string Walk = "move_m@brave";

        private DateTime _stamp;
        private int _nextRead;

        public void Reload()
        {
            if (Game.GameTime < _nextRead) return;
            _nextRead = Game.GameTime + 1000;
            try
            {
                string file = Path.Combine(Switches.Folder, "primera-persona.txt");
                if (!File.Exists(file)) File.WriteAllText(file, Defaults);
                var stamp = File.GetLastWriteTimeUtc(file);
                if (stamp == _stamp) return;
                _stamp = stamp;
                foreach (var line in File.ReadAllLines(file)) Read(line);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private void Read(string line)
        {
            var parts = line.Split('=');
            if (parts.Length != 2) return;
            string key = parts[0].Trim(), text = parts[1].Trim();
            if (key == "andar") { Walk = text == "0" ? "" : text; return; }
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) return;
            value = Math.Max(0f, value);
            switch (key)
            {
                case "golpe_ligero": LightHit = value; break;
                case "golpe_pesado": HeavyHit = value; break;
                case "recibir": Hurt = value; break;
                case "mareo": Daze = value; break;
                case "esprint": Sprint = value; break;
                case "velocidad": MoveRate = Math.Min(value, 1.15f); break;
                case "velocidad_esprint": SprintRate = Math.Min(value, 1.49f); break;
                case "correr_desde": RunFrom = Math.Min(value, 1f); break;
            }
        }
    }
}
