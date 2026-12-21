using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>
    /// Rastro de lo último que hacía el mod, para los cierres bruscos del juego. Guarda los últimos pasos en un fichero
    /// proyectado en memoria: lo escrito sobrevive aunque el proceso muera en medio de una llamada del juego, cosa que un
    /// fichero de texto escrito de vez en cuando no puede garantizar. Al arrancar tras un cierre brusco se vuelca a cierres.txt.
    /// </summary>
    internal static class Breadcrumb
    {
        private const int Slots = 400, SlotSize = 160, Header = 16;
        private static readonly object Lock = new object();
        private static MemoryMappedViewAccessor _view;
        private static MemoryMappedFile _file;
        private static int _count;

        /// <summary>Los últimos pasos del arranque anterior, del más viejo al más reciente.</summary>
        public static string[] Previous { get; private set; } = new string[0];

        public static void Begin(string folder)
        {
            lock (Lock)
            {
                if (_view != null) return;
                try
                {
                    string path = Path.Combine(folder, "ultimo-paso.bin");
                    _file = MemoryMappedFile.CreateFromFile(path, FileMode.OpenOrCreate, null, Header + Slots * SlotSize);
                    _view = _file.CreateViewAccessor();
                    Previous = ReadAll();
                    var blank = new byte[Header + Slots * SlotSize];
                    _view.WriteArray(0, blank, 0, blank.Length);
                    _count = 0;
                }
                catch (Exception) { _view = null; }
            }
        }

        /// <summary>Apunta un paso; barato (sin disco): solo escribe en memoria compartida con el fichero.</summary>
        public static void Step(string text)
        {
            if (_view == null) return;
            lock (Lock)
            {
                try
                {
                    var bytes = Encoding.UTF8.GetBytes(DateTime.Now.ToString("HH:mm:ss.fff") + " f" + SafeFrame() + " " + text);
                    int length = Math.Min(bytes.Length, SlotSize - 1);
                    long offset = Header + (long)(_count % Slots) * SlotSize;
                    _view.WriteArray(offset, bytes, 0, length);
                    _view.Write(offset + length, (byte)0);
                    _count++;
                    _view.Write(0, _count);
                }
                catch (Exception) { }
            }
        }

        private static int SafeFrame()
        {
            try { return GTA.Game.FrameCount; } catch (Exception) { return 0; }
        }

        private static string[] ReadAll()
        {
            int count = _view.ReadInt32(0);
            if (count <= 0) return new string[0];
            int from = Math.Max(0, count - Slots);
            var lines = new string[count - from];
            for (int i = from; i < count; i++)
            {
                var buffer = new byte[SlotSize];
                _view.ReadArray(Header + (long)(i % Slots) * SlotSize, buffer, 0, SlotSize);
                int end = Array.IndexOf(buffer, (byte)0);
                lines[i - from] = Encoding.UTF8.GetString(buffer, 0, end < 0 ? SlotSize : end);
            }
            return lines;
        }
    }
}
