namespace UltimoRefugio.Campaign
{
    internal enum CampaignState { Off, Waiting, Running, Finished }

    /// <summary>Lo que se guarda: estado, misión y punto de control. Línea <c>campana=</c> de la partida.</summary>
    internal sealed class CampaignProgress
    {
        public const string Key = "campana";

        public CampaignState State = CampaignState.Off;
        public int Mission;
        public int Checkpoint;

        public string SaveLine => Key + "=" + (int)State + ";" + Mission + ";" + Checkpoint;

        public static CampaignProgress Parse(string text)
        {
            var progress = new CampaignProgress();
            var parts = text?.Split(';');
            if (parts == null || parts.Length != 3 || !int.TryParse(parts[0], out int state)
                || !int.TryParse(parts[1], out int mission) || !int.TryParse(parts[2], out int checkpoint)
                || state < 0 || state > 3) return progress;
            progress.State = (CampaignState)state;
            progress.Mission = System.Math.Max(0, mission);
            progress.Checkpoint = System.Math.Max(0, checkpoint);
            return progress;
        }
    }
}
