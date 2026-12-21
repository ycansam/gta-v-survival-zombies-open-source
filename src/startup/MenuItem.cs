namespace UltimoRefugio.Startup
{
    /// <summary>Fila del menú principal: etiqueta, descripción y si se puede elegir.</summary>
    internal sealed class MenuItem
    {
        public string Label { get; }
        public string Detail { get; }
        public bool Enabled { get; }

        public MenuItem(string label, string detail, bool enabled = true)
        {
            Label = label;
            Detail = detail;
            Enabled = enabled;
        }
    }
}
