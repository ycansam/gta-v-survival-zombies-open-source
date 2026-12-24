using System;
using System.IO;
using GTA;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>Cada 30 s apunta FPS medio y mínimo y cuántos objetos hay, para encontrar qué provoca los cierres.</summary>
    internal sealed class PerfLog
    {
        private const int EveryMs = 30000;

        private readonly string _path;
        private readonly Func<string> _extra;
        private double _sum;
        private int _count, _next;
        private float _min = float.MaxValue;

        public PerfLog(string path, Func<string> extra)
        {
            _path = path;
            _extra = extra;
        }

        public void Sample()
        {
            float fps = Game.FPS;
            _sum += fps;
            _count++;
            if (fps < _min) _min = fps;
            if (Game.GameTime < _next && _next - Game.GameTime < EveryMs * 2) return;
            _next = Game.GameTime + EveryMs;
            var at = Game.Player.Character.Position;
            string line = $"{DateTime.Now:HH:mm:ss} pos={at.X:0},{at.Y:0} zona={Zones.Name(at)} fps={_sum / Math.Max(1, _count):0} min={_min:0}"
                + $" props_mundo={World.PropCount} peds={World.PedCount} veh={World.VehicleCount} {_extra()} {EngineLimits.LimitsStatus.Summary()}";
            _sum = 0;
            _count = 0;
            _min = float.MaxValue;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.AppendAllText(_path, line + Environment.NewLine);
            }
            catch (IOException) { }
        }
    }
}
