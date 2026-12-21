using System;
using GTA.Math;

namespace UltimoRefugio.Saves
{
    /// <summary>Resumen de una partida guardada, leído de su archivo sin cargarla.</summary>
    internal sealed class SlotInfo
    {
        public int Number { get; set; }
        public string Path { get; set; }
        /// <summary>Nombre propio de una partida importada; vacío para las normales.</summary>
        public string Label { get; set; }
        public DateTime Modified { get; set; }
        public int Level { get; set; }
        public int Hour { get; set; }
        public Vector3? Position { get; set; }

        public string Title => string.IsNullOrEmpty(Label) ? "Partida " + Number : "Partida " + Number + " (" + Label + ")";
    }
}
