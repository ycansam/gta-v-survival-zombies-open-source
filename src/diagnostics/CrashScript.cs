using System;
using System.IO;
using System.Linq;
using System.Text;
using GTA;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>
    /// Para saber qué pasaba justo antes de un cierre brusco del juego: cada medio segundo deja el estado en
    /// ultimo-estado.txt. Si al arrancar sigue sin la marca de cierre limpio, el juego se cerró de golpe y
    /// el estado se copia a cierres.txt.
    /// </summary>
    public sealed class CrashScript : Script
    {
        private const string Clean = "CIERRE LIMPIO";
        private readonly string _state, _report;
        private int _writeAt, _countAt;
        private int _peds, _vehicles, _props;
        private float _fps = 60f;

        public CrashScript()
        {
            string folder = Path.Combine(BaseDirectory, "UltimoRefugio");
            Directory.CreateDirectory(folder);
            _state = Path.Combine(folder, "ultimo-estado.txt");
            _report = Path.Combine(folder, "cierres.txt");
            Breadcrumb.Begin(folder);
            Switches.Load(folder);
            Breadcrumb.Step("interruptores: " + Switches.Summary());
            Archive();
            Tick += (s, e) => Write();
            Aborted += (s, e) => Mark(Clean);
        }

        private void Archive()
        {
            try
            {
                if (!File.Exists(_state)) return;
                string text = File.ReadAllText(_state);
                if (text.Contains(Clean)) return;
                string steps = string.Join(Environment.NewLine + "  ", Breadcrumb.Previous);
                File.AppendAllText(_report, $"=== cierre brusco detectado al arrancar {DateTime.Now:yyyy-MM-dd HH:mm:ss} ==={Environment.NewLine}ULTIMOS PASOS ANTES DEL CIERRE (el último es lo que se estaba haciendo):{Environment.NewLine}  {steps}{Environment.NewLine}{text}{Environment.NewLine}");
            }
            catch (IOException) { }
        }

        private void Mark(string line)
        {
            try { File.AppendAllText(_state, line + Environment.NewLine); } catch (IOException) { }
        }

        private void Write()
        {
            int now = Game.GameTime;
            if (now < _writeAt) return;
            _writeAt = now + 500;
            _fps = _fps * 0.8f + Game.FPS * 0.2f;
            var text = new StringBuilder();
            try
            {
                var player = Game.Player.Character;
                var at = player.Position;
                text.AppendLine($"hora real {DateTime.Now:HH:mm:ss}  hora juego {World.CurrentTimeOfDay}  cargando={Game.IsLoading}");
                text.AppendLine($"pos=({at.X:0},{at.Y:0},{at.Z:0}) en coche={player.IsInVehicle()} vivo={player.IsAlive} fps={_fps:0}");
                if (!Game.IsLoading && now >= _countAt)
                {
                    _countAt = now + 2000;
                    _peds = World.PedCount;
                    _vehicles = World.VehicleCount;
                    _props = World.PropCount;
                }
                text.AppendLine($"personajes={_peds} vehiculos={_vehicles} objetos={_props}  capacidad_personajes={World.PedCapacity} capacidad_vehiculos={World.VehicleCapacity} capacidad_objetos={World.PropCapacity} pico_personajes={UltimoRefugio.Spawning.Pools.PeakPeds}");
                EngineLimits.LimitsStatus.Update(now);
                text.AppendLine(EngineLimits.LimitsStatus.Summary());
                text.AppendLine("interruptores: " + Switches.Summary());
                text.AppendLine("últimos eventos del mod:");
                foreach (string line in StuckLog.Recent().Reverse().Take(25).Reverse()) text.AppendLine("  " + line);
                File.WriteAllText(_state, text.ToString());
            }
            catch (Exception) { }
        }
    }
}
