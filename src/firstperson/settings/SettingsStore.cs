using System;
using System.Globalization;
using System.IO;
using System.Text;
using GTA;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.FirstPerson
{
    /// <summary>Guarda y relee en caliente primera-persona.txt (clave=valor).</summary>
    internal sealed class SettingsStore
    {
        private DateTime _stamp;
        private int _nextRead;

        public FirstPersonSettings Values { get; } = new FirstPersonSettings();

        private static string Path_ => Path.Combine(Switches.Folder, "primera-persona.txt");

        public void Reload()
        {
            if (Switches.Folder == null || Game.GameTime < _nextRead) return;
            _nextRead = Game.GameTime + 1000;
            try
            {
                if (!File.Exists(Path_)) { Save(); return; }
                var stamp = File.GetLastWriteTimeUtc(Path_);
                if (stamp == _stamp) return;
                _stamp = stamp;
                foreach (var line in File.ReadAllLines(Path_)) Read(line);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public void Save()
        {
            var v = Values;
            var text = new StringBuilder("# Primera persona. Se relee cada segundo. En las intensidades, 0 = apagado.\r\n");
            void Add(string key, object value) =>
                text.Append(key).Append('=').Append(Convert.ToString(value, CultureInfo.InvariantCulture)).Append("\r\n");
            Add("activado", v.Enabled ? 1 : 0);
            Add("cabeceo", v.HeadBob);
            Add("balanceo_arma", v.Sway);
            Add("sacudidas", v.Shakes);
            Add("respiracion", v.Breath);
            Add("heridas", v.Injury);
            Add("inclinacion", v.Lean);
            Add("vehiculo", v.Vehicle);
            Add("suavizado", v.Smoothing);
            Add("sonido_cuerpo", v.Sound);
            Add("gestos", v.Gestures ? 1 : 0);
            Add("andar_por_estado", v.MovementStates ? 1 : 0);
            Add("velocidad", v.MoveRate);
            Add("velocidad_esprint", v.SprintRate);
            Add("andar", v.Walk.Length == 0 ? "0" : v.Walk);
            Add("golpe_ligero", v.LightHit);
            Add("golpe_pesado", v.HeavyHit);
            Add("recibir", v.Hurt);
            Add("mareo", v.Daze);
            Add("linterna_sitio", v.TorchMount);
            Add("linterna_tono", v.TorchTone);
            Add("linterna_potencia", v.TorchPower);
            try
            {
                File.WriteAllText(Path_, text.ToString());
                _stamp = File.GetLastWriteTimeUtc(Path_);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private void Read(string line)
        {
            var parts = line.Split('=');
            if (parts.Length != 2 || line.StartsWith("#")) return;
            string key = parts[0].Trim(), text = parts[1].Trim();
            var v = Values;
            if (key == "andar") { v.Walk = text == "0" ? "" : text; return; }
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n)) return;
            n = Math.Max(0f, Math.Min(2f, n));
            switch (key)
            {
                case "activado": v.Enabled = n > 0f; break;
                case "cabeceo": v.HeadBob = n; break;
                case "balanceo_arma": v.Sway = n; break;
                case "sacudidas": v.Shakes = n; break;
                case "respiracion": v.Breath = n; break;
                case "heridas": v.Injury = n; break;
                case "inclinacion": v.Lean = n; break;
                case "vehiculo": v.Vehicle = n; break;
                case "suavizado": v.Smoothing = Math.Min(n, 1f); break;
                case "sonido_cuerpo": v.Sound = Math.Min(n, 1f); break;
                case "gestos": v.Gestures = n > 0f; break;
                case "andar_por_estado": v.MovementStates = n > 0f; break;
                case "velocidad": v.MoveRate = Math.Min(n, 1.15f); break;
                case "velocidad_esprint": v.SprintRate = Math.Min(n, 1.49f); break;
                case "golpe_ligero": v.LightHit = n; break;
                case "golpe_pesado": v.HeavyHit = n; break;
                case "recibir": v.Hurt = n; break;
                case "mareo": v.Daze = n; break;
                case "linterna_sitio": v.TorchMount = (int)n; break;
                case "linterna_tono": v.TorchTone = (int)n; break;
                case "linterna_potencia": v.TorchPower = n; break;
            }
        }
    }
}
