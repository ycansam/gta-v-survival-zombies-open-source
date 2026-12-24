using GTA;
using UltimoRefugio.Saves;

namespace UltimoRefugio.Startup
{
    internal enum StartOutcome { Waiting, Enter, Exit }

    /// <summary>
    /// Arranque con menú: tapa el juego, muestra el menú principal y, según lo elegido, deja activa una partida
    /// (el mod la carga con su pantalla de carga) o devuelve el control a GTA.
    /// </summary>
    internal sealed class StartupFlow
    {
        private readonly BootCover _cover = new BootCover();
        private readonly MainMenu _menu;
        private bool _opened;

        public StartupFlow(SaveSlots slots, bool enabled)
        {
            Slots = slots;
            _menu = new MainMenu(slots);
            Active = enabled;
        }

        public SaveSlots Slots { get; }

        /// <summary>Verdadero mientras el menú debe salir antes de crear la partida.</summary>
        public bool Active { get; private set; }

        /// <summary>Tras Enter: si hay que llevar al jugador a donde guardó (falso en partida nueva).</summary>
        public bool Resume { get; private set; }

        /// <summary>Vuelve a mostrar el menú principal con el juego ya en marcha.</summary>
        public void Reopen()
        {
            _opened = false;
            Active = true;
        }

        public StartOutcome Update()
        {
            _cover.Hold();
            if (!_opened)
            {
                _opened = true;
                _menu.Open();
            }
            var choice = _menu.Update();
            switch (choice)
            {
                case MainChoice.Continue:
                case MainChoice.Load:
                case MainChoice.New:
                    Slots.Activate(_menu.Slot);
                    Resume = choice != MainChoice.New;
                    Active = false;
                    // Sigue en negro: la carga del mod toma el relevo.
                    _cover.Release(false);
                    return StartOutcome.Enter;
                case MainChoice.Exit:
                    Close();
                    return StartOutcome.Exit;
                default:
                    return StartOutcome.Waiting;
            }
        }

        /// <summary>Quita la tapa y aclara; sirve para salir al juego, fallos y misiones.</summary>
        public void Close()
        {
            if (!Active && !_cover.On) return;
            Active = false;
            _cover.Release(true);
        }
    }
}
