using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CodeWalker.GameFiles;

namespace NightPatch
{
    /// <summary>Lectura y sustitución de archivos dentro de un .rpf.</summary>
    internal sealed class Archive
    {
        private readonly RpfFile _rpf;

        public Archive(string path)
        {
            _rpf = new RpfFile(path, Path.GetFileName(path));
            _rpf.ScanStructure(null, error => Console.Error.WriteLine(error));
        }

        public IEnumerable<RpfFileEntry> Files(Func<string, bool> match) =>
            _rpf.AllEntries.OfType<RpfFileEntry>().Where(e => match(e.Path.ToLowerInvariant())).ToList();

        /// <summary>El juego admite el archivo sin cifrar en la carpeta mods; cifrado no se puede reescribir.</summary>
        public void Unlock() => RpfFile.EnsureValidEncryption(_rpf, file => true);

        public byte[] Read(RpfFileEntry entry) => entry.File.ExtractFile(entry);

        public void Write(RpfFileEntry entry, byte[] data) =>
            RpfFile.CreateFile(entry.Parent, entry.Name, data, true);
    }
}
