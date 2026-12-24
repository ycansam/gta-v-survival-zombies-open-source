using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Campaign;

namespace CampaignSim
{
    internal static class Program
    {
        private static readonly List<string> Errors = new List<string>();
        private static readonly HashSet<string> Lines = new HashSet<string>();

        private static int Main(string[] args)
        {
            var missions = CampaignBook.Build();
            Check(missions.Length == 18, $"hay {missions.Length} misiones y no 18");
            for (int i = 0; i < missions.Length; i++) Check(missions[i].Number == i + 1, $"la misión {i + 1} está desordenada");

            // 1. De principio a fin, guardando cada vez que la campaña lo pide.
            var saves = new List<(string Line, Spot At)>();
            var (runner, stage) = New(null, default);
            runner.Changed += () => saves.Add((runner.Progress.SaveLine, stage.Position));
            runner.Begin();
            var done = Play(runner, stage, "recorrido completo");
            Check(done.SetEquals(Enumerable.Range(1, 18)), "no se han jugado las 18: " + string.Join(",", done));
            int spoken = Lines.Count;
            Check(Lines.Select(l => l.Split('|')[0]).Distinct().Count() == spoken, "hay identificadores de frase repetidos");

            // 2. Cargar cada guardado en un juego recién arrancado y terminar desde ahí.
            foreach (var save in saves.Distinct())
            {
                var (again, fresh) = New(save.Line.Split('=')[1], save.At);
                if (again.Progress.State == CampaignState.Finished) continue;
                Check(again.Progress.SaveLine == save.Line, "la partida no se lee igual que se escribió: " + save.Line);
                Play(again, fresh, "reanudando " + save.Line);
            }

            // 2b. Morir en cada paso: se reaparece en ese mismo paso, apartado de los enemigos, y se puede terminar.
            int deaths = DieEverywhere(missions);

            // 2c. Guardar en cada paso y cargar (o morir): ni se repite nada ni se pierde ni se duplica equipo.
            int steps = Reloads.Check(missions, New, (r, s, label, after) => Play(r, s, label, after: after), Errors);

            // 3. Saltando todas las cinemáticas.
            var (skipper, quick) = New(null, default);
            skipper.Begin();
            Play(skipper, quick, "saltando escenas", skipScenes: true);

            // 4. Saltando todos los objetivos desde el menú.
            var (menu, board) = New(null, default);
            menu.Begin();
            for (int i = 0; i < 2000 && menu.Progress.State != CampaignState.Finished; i++)
            {
                menu.Update();
                menu.Skip();
            }
            Check(menu.Progress.State == CampaignState.Finished, "saltando objetivos no se llega al final");

            // 5. El perro: fuera hasta la misión 8, dentro después; partida sin campaña, como siempre.
            var (dog, _) = New("1;0;0", default);
            Check(!dog.DogAvailable, "el perro está disponible en la misión 1");
            Check(New("1;8;0", default).Item1.DogAvailable, "el perro no vuelve tras la misión 8");
            Check(New(null, default).Item1.DogAvailable, "una partida sin campaña se queda sin perro");
            Check(New("basura", default).Item1.Progress.State == CampaignState.Off, "una línea corrupta no apaga la campaña");

            // 6. Guion: calles, armas y enemigos junto a un punto de reanudación.
            Audits.Script(missions, Errors);
            Audits.Interiors(Errors);
            Rides.Check(Errors);

            // --frases <archivo>: lista para grabar las voces (voces/<id>.wav).
            if (args.Length == 2 && args[0] == "--frases")
                System.IO.File.WriteAllLines(args[1], new[] { "archivo;frase" }.Concat(Lines.OrderBy(l => l, StringComparer.Ordinal)
                    .Select(l => l.Split(new[] { '|' }, 2)).Select(p => p[0] + ".wav;" + p[1].Replace(";", ","))), System.Text.Encoding.UTF8);

            foreach (var error in Errors.Distinct().Take(40)) Console.WriteLine("FALLO " + error);
            Console.WriteLine($"{missions.Length} misiones, {missions.Sum(m => m.Steps.Count)} pasos, {spoken} frases, {saves.Distinct().Count()} guardados probados, {deaths} muertes probadas, {steps} pasos guardados y recargados, {Errors.Distinct().Count()} fallos");
            return Errors.Count == 0 ? 0 : 1;
        }

        private static int DieEverywhere(Mission[] missions)
        {
            var (runner, stage) = New(null, default);
            var marks = new List<(string Save, ResumeMark Mark)>();
            runner.Begin();
            var seen = new HashSet<ResumeMark>();
            Play(runner, stage, "muertes", after: () =>
            {
                var mark = runner.Mark;
                if (mark != null && seen.Add(mark)) marks.Add((runner.Progress.SaveLine.Split('=')[1], mark));
            });
            foreach (var (save, mark) in marks)
            {
                string where = $"muerte en misión {mark.Mission + 1}, paso {mark.Step}";
                var (again, fresh) = New(save, default);
                Check(again.Resume(mark), where + ": no se admite la reaparición");
                again.Update();
                Check(again.Mark == mark || again.Step > mark.Step, where + $": se sigue en el paso {again.Step}");
                var step = missions[mark.Mission].Steps[mark.Step];
                // La escena coloca al jugador en su marca.
                if (!(step is Scene))
                    Check(fresh.Position.Flat(mark.Safe) < 0.5f, where + $": reaparece a {fresh.Position.Flat(mark.Safe):0} m de su sitio");
                Check(mark.Safe.Flat(mark.Player) <= 60f, where + ": demasiado lejos de donde empezó el paso");
                foreach (var group in mark.Hostiles.Where(g => g.Count > 0))
                    Check(mark.Safe.Flat(group.At) >= group.Radius + 8f, where + $": reaparece encima de '{group.Id}'");
                Play(again, fresh, where);
            }
            return marks.Count;
        }

        private static (CampaignRunner, FakeStage) New(string save, Spot at)
        {
            var stage = new FakeStage(Errors, Lines) { Position = at };
            var runner = new CampaignRunner(CampaignBook.Build(), stage);
            runner.Load(CampaignProgress.Parse(save));
            return (runner, stage);
        }

        private static HashSet<int> Play(CampaignRunner runner, FakeStage stage, string label, bool skipScenes = false, System.Action after = null)
        {
            var played = new HashSet<int>();
            int same = 0;
            (int, int) last = (-1, -1);
            while (runner.Progress.State != CampaignState.Finished && runner.Progress.State != CampaignState.Off)
            {
                if (runner.Progress.State == CampaignState.Running) played.Add(runner.Current.Number);
                Player.Act(runner, stage);
                stage.SkipPressed = skipScenes && runner.InScene && same >= 2;
                runner.Update();
                after?.Invoke();
                var step = runner.Progress.State == CampaignState.Running && runner.Step >= 0 ? runner.Current.Steps[runner.Step] : null;
                if (stage.Dark && (step is Go || step is Use || step is Search || step is Talk || step is Escape || step is Clear))
                    Errors.Add($"{label}: pantalla en negro en un paso jugable ({stage.Where}, misión {runner.Current.Number})");
                stage.Time += 0.5f;
                var now = (runner.Progress.Mission, runner.Step);
                same = now == last ? same + 1 : 0;
                last = now;
                // En el segundo fotograma del paso ya ha puesto lo que tenga que poner.
                if (same >= 1) Audits.Visible(step, stage, $"misión {now.Item1 + 1}, paso {now.Item2}", Errors);
                if (same < 1200) continue;
                Errors.Add($"{label}: atascada en {stage.Where}");
                break;
            }
            Check(!stage.SceneOpen, label + ": termina con una escena abierta");
            return played;
        }

        private static void Check(bool ok, string message)
        {
            if (!ok) Errors.Add(message);
        }
    }
}
