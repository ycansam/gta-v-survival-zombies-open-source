using System;
using System.Collections.Generic;
using System.Text;

namespace UltimoRefugio.EngineLimits
{
    internal enum LimitsState { Starting, Active, SafeMode, Observing, Unknown }

    /// <summary>Una reserva del motor según el plugin ASI.</summary>
    internal sealed class PoolRow
    {
        public uint Hash, CapOriginal, CapRequested, CapReal, Used, Peak, Failures, ItemSize;
        public string Name;
        public int Percent => CapReal == 0 ? 0 : (int)(100L * Used / CapReal);
        public string Label => Name.Length > 0 ? Name : "0x" + Hash.ToString("X8");
    }

    /// <summary>Foto del canal del plugin ASI. Formato fijo, little-endian; sin tipos del juego.</summary>
    internal sealed class LimitsSnapshot
    {
        public const uint Magic = 0x4C4C5255, Version = 1;
        public const int Size = 16384, HeaderSize = 256, RowSize = 80, MaxRows = 64, SequenceAt = 12;
        private const int ReasonAt = 64, ReasonLength = 192, NameLength = 44;

        public LimitsState State;
        public string Reason = "";
        public ulong PrivateBytes, VramUsed, VramBudget;
        public uint HeapOriginalMiB, HeapAppliedMiB, StreamOriginalMiB, StreamAppliedMiB;
        public readonly List<PoolRow> Pools = new List<PoolRow>();

        /// <summary>Nulo si no es el canal, es otra versión o se estaba escribiendo.</summary>
        public static LimitsSnapshot Parse(byte[] data)
        {
            if (data == null || data.Length < HeaderSize || BitConverter.ToUInt32(data, 0) != Magic
                || BitConverter.ToUInt32(data, 4) != Version || (BitConverter.ToUInt32(data, SequenceAt) & 1) != 0) return null;
            uint state = BitConverter.ToUInt32(data, 16);
            var result = new LimitsSnapshot
            {
                State = state < (uint)LimitsState.Unknown ? (LimitsState)state : LimitsState.Unknown,
                Reason = Text(data, ReasonAt, ReasonLength),
                PrivateBytes = BitConverter.ToUInt64(data, 24),
                VramUsed = BitConverter.ToUInt64(data, 32),
                VramBudget = BitConverter.ToUInt64(data, 40),
                HeapOriginalMiB = BitConverter.ToUInt32(data, 48),
                HeapAppliedMiB = BitConverter.ToUInt32(data, 52),
                StreamOriginalMiB = BitConverter.ToUInt32(data, 56),
                StreamAppliedMiB = BitConverter.ToUInt32(data, 60),
            };
            int count = (int)Math.Min(Math.Min(BitConverter.ToUInt32(data, 20), MaxRows), (data.Length - HeaderSize) / RowSize);
            for (int i = 0; i < count; i++)
            {
                int at = HeaderSize + i * RowSize, values = at + 4 + NameLength;
                result.Pools.Add(new PoolRow
                {
                    Hash = BitConverter.ToUInt32(data, at),
                    Name = Text(data, at + 4, NameLength),
                    CapOriginal = BitConverter.ToUInt32(data, values),
                    CapRequested = BitConverter.ToUInt32(data, values + 4),
                    CapReal = BitConverter.ToUInt32(data, values + 8),
                    Used = BitConverter.ToUInt32(data, values + 12),
                    Peak = BitConverter.ToUInt32(data, values + 16),
                    Failures = BitConverter.ToUInt32(data, values + 20),
                    ItemSize = BitConverter.ToUInt32(data, values + 24),
                });
            }
            return result;
        }

        private static string Text(byte[] data, int at, int length)
        {
            int end = Array.IndexOf(data, (byte)0, at, length);
            return Encoding.UTF8.GetString(data, at, (end < 0 ? at + length : end) - at);
        }
    }
}
