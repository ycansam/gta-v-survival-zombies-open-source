using System.Collections.Generic;

namespace UltimoRefugio.Actions
{
    /// <summary>Tarea con duración que se puede interrumpir.</summary>
    internal interface ILongAction
    {
        bool Working { get; }

        /// <summary>Para la animación y libera todo sin entregar nada; deja <see cref="Working"/> en falso.</summary>
        void Abort();
    }

    /// <summary>Las tareas largas del mod: solo una a la vez y cancelación única.</summary>
    internal sealed class LongActions
    {
        private readonly List<ILongAction> _all = new List<ILongAction>();

        public void Add(ILongAction action) => _all.Add(action);

        public bool Busy
        {
            get
            {
                foreach (var action in _all) if (action.Working) return true;
                return false;
            }
        }

        /// <summary>Cancela lo que esté en marcha; verdadero si había algo.</summary>
        public bool AbortAll()
        {
            bool any = false;
            foreach (var action in _all)
            {
                if (!action.Working) continue;
                action.Abort();
                any = true;
            }
            return any;
        }
    }
}
