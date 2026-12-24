using System;
using System.IO;
using System.IO.MemoryMappedFiles;

namespace UltimoRefugio.EngineLimits
{
    /// <summary>Lee el canal de memoria compartida del plugin ASI. Sin plugin devuelve nulo y no pasa nada.</summary>
    internal sealed class LimitsReader
    {
        private const string Name = @"Local\UltimoRefugioLimits";
        private const int Attempts = 3;
        private readonly byte[] _data = new byte[LimitsSnapshot.Size];

        public LimitsSnapshot Read()
        {
            try
            {
                using (var map = MemoryMappedFile.OpenExisting(Name, MemoryMappedFileRights.Read))
                using (var view = map.CreateViewAccessor(0, LimitsSnapshot.Size, MemoryMappedFileAccess.Read))
                    for (int i = 0; i < Attempts; i++)
                    {
                        // Secuencia impar o distinta tras copiar: el plugin estaba escribiendo.
                        uint before = view.ReadUInt32(LimitsSnapshot.SequenceAt);
                        view.ReadArray(0, _data, 0, _data.Length);
                        if ((before & 1) == 0 && view.ReadUInt32(LimitsSnapshot.SequenceAt) == before) return LimitsSnapshot.Parse(_data);
                    }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            return null;
        }
    }
}
