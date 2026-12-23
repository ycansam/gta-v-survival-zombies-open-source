using UltimoRefugio.Ui;

namespace UltimoRefugio.Journal
{
    /// <summary>Registro de misiones: abre, cierra y manda dibujar.</summary>
    internal sealed class JournalPanel
    {
        private readonly JournalBuilder _builder;

        public JournalPanel(JournalBuilder builder) => _builder = builder;

        public bool IsOpen { get; private set; }

        public void Toggle() => IsOpen = !IsOpen;

        public void Close() => IsOpen = false;

        public void Update()
        {
            if (!IsOpen) return;
            if (Pointer.JustPressed(GTA.Control.FrontendCancel))
            {
                Close();
                return;
            }
            JournalView.Draw(_builder.Build());
        }
    }
}
