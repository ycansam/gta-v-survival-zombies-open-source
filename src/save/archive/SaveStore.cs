using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace UltimoRefugio.Saves
{
    /// <summary>
    /// El archivo de partida en disco: se escribe aparte, se verifica releyendo, la anterior queda en <c>.bak</c> y una
    /// partida del formato antiguo se conserva en <c>.antiguo</c>.
    /// </summary>
    internal sealed class SaveStore
    {
        private const string Backup = ".bak", Temporary = ".tmp", Legacy = ".antiguo", Broken = ".corrupto";

        /// <summary>Copias que acompañan a una partida: se borran con ella.</summary>
        public static readonly string[] Companions = { Backup, Temporary, Legacy, Broken };

        private readonly string _path;
        private readonly Action<string> _trace;

        public SaveStore(string path, Action<string> trace)
        {
            _path = path;
            _trace = trace;
        }

        public static bool Exists(string path) => File.Exists(path) || File.Exists(path + Backup);

        /// <summary>Vacío si no hay partida. Si el archivo está dañado se usa la copia.</summary>
        /// <exception cref="InvalidDataException">Hay partida y no se puede leer: no se debe empezar otra encima.</exception>
        public Dictionary<string, string> Read()
        {
            if (!Exists(_path)) return new Dictionary<string, string>();
            if (TryLoad(_path, out var data, out _)) return data;
            if (TryLoad(_path + Backup, out data, out _))
            {
                _trace("guardado: " + Path.GetFileName(_path) + " dañado o ausente, se usa la copia .bak");
                return data;
            }
            throw new InvalidDataException("La partida y su copia están dañadas: " + _path);
        }

        public void Write(IDictionary<string, string> data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path)));
            string temporary = _path + Temporary;
            var bytes = new UTF8Encoding(false).GetBytes(SaveCodec.Write(data));
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (!TryLoad(temporary, out var written, out _) || written.Count != data.Count
                || data.Any(p => !written.TryGetValue(p.Key, out var value) || value != p.Value))
                throw new IOException("Lo escrito no coincide con la partida: " + temporary);
            if (!File.Exists(_path))
            {
                File.Move(temporary, _path);
                return;
            }
            if (TryLoad(_path, out _, out bool legacy))
            {
                if (legacy && !File.Exists(_path + Legacy)) File.Copy(_path, _path + Legacy);
                File.Replace(temporary, _path, _path + Backup);
                return;
            }
            // La dañada no puede sustituir a la copia buena: se aparta.
            File.Copy(_path, _path + Broken, true);
            File.Delete(_path);
            File.Move(temporary, _path);
        }

        /// <summary>Pasa a JSON una partida del formato antiguo, conservando el original.</summary>
        public void Migrate()
        {
            if (!File.Exists(_path) || !TryLoad(_path, out var data, out bool legacy) || !legacy) return;
            Write(data);
            _trace("guardado: partida antigua convertida, original en " + Path.GetFileName(_path) + Legacy);
        }

        private static bool TryLoad(string path, out Dictionary<string, string> data, out bool legacy)
        {
            data = null;
            legacy = false;
            if (!File.Exists(path)) return false;
            try { return SaveCodec.TryRead(File.ReadAllText(path), out data, out legacy); }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
