using System;
using System.Diagnostics;
using System.IO;

namespace UltimoRefugio.Startup
{
    /// <summary>Distingue el primer arranque tras abrir el juego de una recarga del script (Insert), que lo ve el mismo proceso.</summary>
    internal static class SessionMarker
    {
        /// <summary>Verdadero la primera vez por proceso de juego; apunta el proceso en <paramref name="file"/>.</summary>
        public static bool FirstRun(string file)
        {
            string id;
            try
            {
                var process = Process.GetCurrentProcess();
                id = process.Id + ":" + process.StartTime.Ticks;
            }
            catch (Exception) { return true; }
            try
            {
                bool same = File.Exists(file) && File.ReadAllText(file).Trim() == id;
                if (!same) File.WriteAllText(file, id);
                return !same;
            }
            catch (IOException) { return true; }
        }
    }
}
