using System;
using UltimoRefugio.Items;

namespace UltimoRefugio.Interiors.Loot
{
    /// <summary>El interior en el que está el jugador, ya resuelto: clave de guardado, ciclo y lugar de botín.</summary>
    internal sealed class InteriorVisit
    {
        public string Key;
        public int Cycle, Handle;
        public float Quality;
        public LootPlace Place;
        public MloShape Shape;
        public Func<int, string> RoomName;
    }
}
