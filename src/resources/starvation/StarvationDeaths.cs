using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace UltimoRefugio.Resources
{
    /// <summary>Con qué hambre y sed se vuelve tras morir.</summary>
    internal enum ReviveNeeds
    {
        /// <summary>Muerte por otra causa: las guardadas, con un mínimo.</summary>
        Floor,
        /// <summary>Muerte por hambre o sed: exactamente las guardadas.</summary>
        Saved,
        /// <summary>Demasiadas seguidas: llenas, para poder seguir jugando.</summary>
        Full,
    }

    /// <summary>
    /// Cuenta las muertes por hambre o sed dentro de una ventana de tiempo real. Va en un archivo aparte de la partida:
    /// cargar no puede borrar la cuenta.
    /// </summary>
    internal sealed class StarvationDeaths
    {
        private readonly string _path;
        private readonly int _allowed;
        private readonly TimeSpan _window;

        public StarvationDeaths(string path, int allowed, TimeSpan window)
        {
            _path = path;
            _allowed = allowed;
            _window = window;
        }

        /// <summary>Muertes apuntadas en la ventana.</summary>
        public int Count { get; private set; }

        /// <summary>Apunta una muerte; al pasar del máximo pide llenar las barras y empieza la cuenta de nuevo.</summary>
        public ReviveNeeds Register(DateTime now)
        {
            var recent = Read().Where(t => t <= now && now - t < _window).ToList();
            recent.Add(now);
            Count = recent.Count;
            bool tooMany = recent.Count > _allowed;
            Write(tooMany ? new List<DateTime>() : recent);
            return tooMany ? ReviveNeeds.Full : ReviveNeeds.Saved;
        }

        private IEnumerable<DateTime> Read()
        {
            if (!File.Exists(_path)) yield break;
            foreach (var line in File.ReadAllLines(_path))
                if (long.TryParse(line, NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks)
                    && ticks >= 0 && ticks <= DateTime.MaxValue.Ticks) yield return new DateTime(ticks);
        }

        private void Write(List<DateTime> times)
        {
            try { File.WriteAllLines(_path, times.Select(t => t.Ticks.ToString(CultureInfo.InvariantCulture))); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
