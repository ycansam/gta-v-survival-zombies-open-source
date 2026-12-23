using System.Collections.Generic;

namespace UltimoRefugio.Actions
{
    /// <summary>El mismo aviso no se repite mientras el anterior sigue en pantalla.</summary>
    internal sealed class NoticeFilter
    {
        private const int WindowMs = 4000;
        private readonly Dictionary<string, int> _shown = new Dictionary<string, int>();

        public bool Allow(string text, int now)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (_shown.TryGetValue(text, out int at) && now >= at && now - at < WindowMs) return false;
            if (_shown.Count > 64) _shown.Clear();
            _shown[text] = now;
            return true;
        }
    }
}
