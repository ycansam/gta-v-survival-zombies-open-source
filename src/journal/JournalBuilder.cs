using UltimoRefugio.Campaign;
using UltimoRefugio.Events;
using UltimoRefugio.People;

namespace UltimoRefugio.Journal
{
    /// <summary>Junta el estado de la campaña, la radio y los favores en una <see cref="JournalData"/>.</summary>
    internal sealed class JournalBuilder
    {
        private readonly CampaignHost _campaign;
        private readonly Emergencies _emergencies;
        private readonly Conversation _talk;

        public JournalBuilder(CampaignHost campaign, Emergencies emergencies, Conversation talk)
        {
            _campaign = campaign;
            _emergencies = emergencies;
            _talk = talk;
        }

        public JournalData Build()
        {
            var data = new JournalData();
            Campaign(data);
            Side(data);
            return data;
        }

        private void Campaign(JournalData data)
        {
            var missions = _campaign.Missions;
            var state = _campaign.State;
            int current = state == CampaignState.Off ? -1
                : state == CampaignState.Finished ? missions.Count : _campaign.MissionIndex;
            for (int i = 0; i < missions.Count; i++)
            {
                var mission = missions[i];
                var at = i < current ? MissionState.Done : i == current ? MissionState.Current : MissionState.Locked;
                data.Missions.Add(new MissionLine
                {
                    State = at,
                    Label = mission.Number + ". " + (at == MissionState.Locked ? "???" : mission.Title),
                });
            }
            data.Progress = System.Math.Max(0, System.Math.Min(current, missions.Count)) + " de " + missions.Count + " cumplidas";
            if (state == CampaignState.Off)
            {
                data.Heading = "La campaña no ha empezado";
                data.Objective = "Empiézala desde el menú.";
            }
            else if (state == CampaignState.Finished)
            {
                data.Heading = "Campaña completada";
                data.Objective = "No queda ningún objetivo.";
            }
            else
            {
                var mission = missions[current];
                data.Heading = "Misión " + mission.Number + ": " + mission.Title;
                data.Objective = _campaign.Objective ?? mission.Brief;
            }
        }

        private void Side(JournalData data)
        {
            if (_emergencies.Active)
            {
                int left = _emergencies.SecondsLeft;
                data.Side.Add(new SideLine
                {
                    Title = "Llamada de socorro",
                    Detail = "Ve al punto rojo del mapa · quedan " + left / 60 + ":" + (left % 60).ToString("00"),
                });
            }
            foreach (var person in _talk.Pending)
                data.Side.Add(new SideLine
                {
                    Title = person.Name,
                    Detail = "Llevarle " + person.Favor.Amount + " de " + person.Favor.Wants.ToString().ToLower(),
                });
            foreach (var person in _talk.Completed)
                data.Side.Add(new SideLine { Title = person.Name, Detail = "Encargo entregado", Done = true });
        }
    }
}
