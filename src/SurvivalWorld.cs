using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Saves;
using UltimoRefugio.Saves.Roster;

namespace UltimoRefugio
{
    /// <summary>La gente y los transportes tal como estaban en el último guardado del mundo.</summary>
    internal sealed partial class Survival
    {
        // Solo cambia al guardar de verdad: un apunte de mochila no mueve a nadie al lugar de una pelea.
        private string[] _actorLines = new string[0];

        private void CaptureActors()
        {
            Fallen.Scan();
            _actorLines = new[]
            {
                _traffic.SaveLine, _traffic.DueLine, _encounters.SaveLine, _encounters.NextLine, _encounters.CensusLine, _encounters.RefillLine, _outposts.PostsLine,
                _strongholds.GarrisonLine, _strongholds.RaidersLine, _strongholds.AngryLine, _strongholds.NextRaidLine,
                _companions.SaveLine, Fallen.SaveLine,
            };
        }

        private void RestoreActors(Dictionary<string, string> data)
        {
            _actorLines = data.Where(p => ActorKeys.Contains(p.Key)).Select(p => p.Key + "=" + p.Value).ToArray();
            Fallen.Restore(SaveFile.List(data, "fallen"));
            _traffic.Restore(SaveFile.List(data, "convoys"), SaveFile.List(data, "convoydue"));
            _encounters.Restore(SaveFile.List(data, "encounters"), SaveFile.Number(data, "encnext", 0),
                SaveFile.List(data, "banditcensus"), SaveFile.Number(data, "banditrefill", 0));
            _outposts.RestorePosts(SaveFile.List(data, "posts"));
            _strongholds.RestoreActors(SaveFile.List(data, "garrisons"), SaveFile.List(data, "raiders"),
                SaveFile.List(data, "angry"), SaveFile.Number(data, "raidnext", 0));
            _companions.RestoreSaved(SaveFile.List(data, "companions"));
        }

        private static readonly string[] ActorKeys =
            { "convoys", "convoydue", "encounters", "encnext", "banditcensus", "banditrefill", "posts", "garrisons", "raiders", "angry", "raidnext", "companions", "fallen" };

        // Vehículos que ya van en las líneas de gente: fotografiarlos los duplicaría al cargar.
        private System.Collections.Generic.List<VehicleRecord> SavedActorCars() => _actorLines
            .SelectMany(line => GroupRecord.List(line.Substring(line.IndexOf('=') + 1).Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries)))
            .SelectMany(g => g.Vehicles).ToList();

        private bool SavedElsewhere(GTA.Vehicle car, System.Collections.Generic.List<VehicleRecord> actorCars) =>
            _traffic.Bodies.Any(b => b.DistanceTo2D(car.Position) < 28f) || _campaign.Owns(car) || _madWorkshop.Owns(car)
            || actorCars.Any(r => r.Model == car.Model.Hash && car.Position.DistanceTo(new GTA.Math.Vector3(r.X, r.Y, r.Z)) < 2f);

        // Cuántos de cada tipo lleva la partida.
        private string ActorCounts() => "gente: " + string.Join(" ", _actorLines.Select(line =>
        {
            var parts = line.Split(new[] { '=' }, 2);
            if (parts[0] == "encnext" || parts[0] == "raidnext" || parts[0] == "banditrefill") return null;
            var entries = parts[1].Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (parts[0] == "convoys" || parts[0] == "convoydue" || parts[0] == "banditcensus" || parts[0] == "angry" || parts[0] == "fallen")
                return parts[0] + "=" + entries.Length;
            var groups = GroupRecord.List(entries);
            return $"{parts[0]}={groups.Count} grupos/{groups.Sum(g => g.Actors.Count)} personas/{groups.Sum(g => g.Vehicles.Count)} vehículos";
        }).Where(s => s != null));
    }
}
