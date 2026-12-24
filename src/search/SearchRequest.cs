using System;
using GTA.Math;
using UltimoRefugio.Config;

namespace UltimoRefugio.Search
{
    /// <summary>Una búsqueda pedida: el botín se genera y se marca solo en <see cref="Done"/>, así cancelar no consume.</summary>
    internal sealed class SearchRequest
    {
        public string Title;
        public Vector3 At;
        public SearchKind Kind;
        /// <summary>Falso si lo que se registra ha desaparecido o se ha movido.</summary>
        public Func<bool> Valid;
        public Action Done;
        /// <summary>Acción mantenida: dura <see cref="HoldMs"/> y se abandona en cuanto <see cref="Held"/> da falso.</summary>
        public int HoldMs;
        public Func<bool> Held;
    }
}
