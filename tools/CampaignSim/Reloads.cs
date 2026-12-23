using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Campaign;

namespace CampaignSim
{
    /// <summary>Guarda en cada paso (y a mitad de él), y comprueba que cargar o morir sigue justo ahí.</summary>
    internal static class Reloads
    {
        private sealed class Snapshot
        {
            public string Progress, Step, Where;
            public int Mission, Index, Done, Alive;
            public Spot At;
            public ResumeMark Death;
            public Dictionary<string, int> Gear;
        }

        public static int Check(Mission[] missions, Func<string, Spot, (CampaignRunner, FakeStage)> create,
            Action<CampaignRunner, FakeStage, string, Action> play, List<string> errors)
        {
            var (runner, stage) = create(null, default);
            var saves = new List<Snapshot>();
            var seen = new HashSet<(int, int, int)>();
            runner.Begin();
            play(runner, stage, "guardar en cada paso", () =>
            {
                var saved = runner.Saved;
                if (saved == null || !seen.Add((saved.Mission, saved.Step, saved.Done))) return;
                saves.Add(new Snapshot
                {
                    Progress = runner.Progress.SaveLine.Split('=')[1],
                    Step = ResumeMarkText.Line(saved).Substring(ResumeMarkText.Key.Length + 1),
                    Where = $"misión {saved.Mission + 1}, paso {saved.Step}" + (saved.Done != 0 ? $" (hecho {saved.Done})" : ""),
                    Mission = saved.Mission, Index = saved.Step, Done = saved.Done, At = stage.Position,
                    Alive = saved.Hostiles.Sum(h => h.Count), Death = Copy(runner.Mark),
                    Gear = new Dictionary<string, int>(stage.Gear),
                });
            });
            var total = stage.Gear;
            foreach (var save in saves)
                foreach (bool died in new[] { false, true })
                    Reload(save, died, missions, create, play, total, errors);
            return saves.Count;
        }

        // Como en el juego: la marca de morir se lee aparte de la del disco.
        private static ResumeMark Copy(ResumeMark mark) =>
            mark == null ? null : ResumeMarkText.Parse(ResumeMarkText.Line(mark).Substring(ResumeMarkText.Key.Length + 1));

        private static void Reload(Snapshot save, bool died, Mission[] missions,
            Func<string, Spot, (CampaignRunner, FakeStage)> create, Action<CampaignRunner, FakeStage, string, Action> play,
            Dictionary<string, int> total, List<string> errors)
        {
            string where = (died ? "morir en " : "cargar en ") + save.Where;
            var (runner, stage) = create(null, save.At);
            foreach (var gear in save.Gear) stage.Receive(gear.Key, gear.Value);
            runner.Load(CampaignProgress.Parse(save.Progress), ResumeMarkText.Parse(save.Step));
            if (died && !runner.Resume(save.Death)) errors.Add(where + ": no se admite la reaparición");
            runner.Update();
            if (runner.Step < save.Index) errors.Add(where + $": vuelve al paso {runner.Step}");
            var step = runner.Current.Steps[save.Index];
            if (runner.Step == save.Index)
            {
                if (step.Partial != save.Done) errors.Add(where + $": pide otra vez lo ya registrado ({step.Partial} de {save.Done})");
                if (runner.Saved.Hostiles.Sum(h => h.Count) != save.Alive) errors.Add(where + ": no quedan los mismos enemigos");
            }
            if (!died && !(step is Scene) && !(step is Ride) && !(step is Tail) && stage.Position.Flat(save.At) > 0.5f)
                errors.Add(where + ": al cargar mueve al jugador");
            play(runner, stage, where, null);
            foreach (var key in total.Keys.Union(stage.Gear.Keys))
            {
                total.TryGetValue(key, out int expected);
                stage.Gear.TryGetValue(key, out int got);
                if (got != expected) errors.Add(where + $": acaba con {got} de {key} y no {expected}");
            }
        }
    }
}
