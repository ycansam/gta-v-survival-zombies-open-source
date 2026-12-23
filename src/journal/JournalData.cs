using System.Collections.Generic;

namespace UltimoRefugio.Journal
{
    internal enum MissionState { Done, Current, Locked }

    /// <summary>Una misión de la campaña tal y como se puede enseñar (las futuras, sin título).</summary>
    internal sealed class MissionLine
    {
        public string Label;
        public MissionState State;
    }

    /// <summary>Un encargo o aviso fuera de la campaña.</summary>
    internal sealed class SideLine
    {
        public string Title, Detail;
        public bool Done;
    }

    /// <summary>Foto del registro que se dibuja; no decide nada.</summary>
    internal sealed class JournalData
    {
        public string Heading, Objective, Progress;
        public readonly List<MissionLine> Missions = new List<MissionLine>();
        public readonly List<SideLine> Side = new List<SideLine>();
    }
}
