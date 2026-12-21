using System.Collections.Generic;

namespace UltimoRefugio.Companion
{
    /// <summary>
    /// Dónde está el perro (con el jugador o esperando en el refugio) y su aspecto, tal como se guardan en la partida.
    /// Línea <c>perro=&lt;0|1&gt;;&lt;aspecto&gt;</c>: 1 = en el refugio.
    /// </summary>
    internal sealed class DogHome
    {
        public DogHome(DogLook look) { Look = look; }

        public DogLook Look { get; }

        /// <summary>Verdadero si el jugador lo ha mandado al refugio y aún no lo ha llamado.</summary>
        public bool AtRefuge { get; set; }

        public string SaveLine => $"perro={(AtRefuge ? 1 : 0)};{Look.Serialize()}";

        public void Load(Dictionary<string, string> data)
        {
            AtRefuge = false;
            Look.Restore(null);
            if (!data.TryGetValue("perro", out var text)) return;
            var parts = text.Split(new[] { ';' }, 2);
            AtRefuge = parts[0] == "1";
            if (parts.Length == 2) Look.Restore(parts[1]);
        }
    }
}
