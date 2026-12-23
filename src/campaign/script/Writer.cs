using System;

namespace UltimoRefugio.Campaign
{
    /// <summary>Atajos para escribir una misión; numera las frases (<c>m03_007</c>) para sus grabaciones.</summary>
    internal sealed class Writer
    {
        public const string You = "Tú", Wife = "Laura", Daniel = "Daniel", Marta = "Marta", Salas = "Dr. Salas", Radio = "Radio";

        public readonly Mission Mission;
        private int _lines;

        public Writer(int number, string title, string brief)
        {
            Mission = new Mission { Number = number, Title = title, Brief = brief };
        }

        public Writer StartsAt(Spot at, string prompt, float radius = 4f)
        {
            Mission.Start = at;
            Mission.StartPrompt = prompt;
            Mission.StartRadius = radius;
            return this;
        }

        public Line L(string speaker, string text) =>
            new Line { Id = "m" + Mission.Number.ToString("00") + "_" + (++_lines).ToString("000"), Speaker = speaker, Text = text };

        public void Add(params Step[] steps) => Mission.Add(steps);

        public void Do(Action<IStage> order, bool replay = true) => Add(new Do(order, replay));

        public void Talk(params Line[] lines) => Add(new Talk { Lines = lines });

        public void Talk(string goal, params Line[] lines) => Add(new Talk { Goal = goal, Lines = lines });

        public void Go(string goal, Spot to, float radius = 6f, bool checkpoint = false) =>
            Add(new Go { Goal = goal, Mark = to, To = to, Radius = radius, Resume = checkpoint ? to : (Spot?)null });

        public void Use(string goal, Spot at, string prompt, float radius = 2.5f) =>
            Add(new Use { Goal = goal, Mark = at, At = at, Prompt = prompt, Radius = radius });

        public void UseOn(string goal, string actor, Spot mark, string prompt) =>
            Add(new Use { Goal = goal, Mark = mark, At = mark, Actor = actor, Prompt = prompt, Radius = 2.8f });

        public void Clue(string goal, params Search.Clue[] clues) => Add(new Search { Goal = goal, Clues = clues });

        public Search.Clue Found(Spot at, string prompt, Line line) =>
            new Search.Clue { At = at, Prompt = prompt, LineId = line.Id, Speaker = line.Speaker, Text = line.Text };

        /// <summary>Punto de control: tras morir o recargar se sigue desde aquí.</summary>
        public void Checkpoint(Spot at) => Add(new Do(_ => { }, false) { Resume = at });

        /// <param name="mark">Dónde tiene que estar el jugador para salir en el encuadre.</param>
        public Scene Scene(Spot? mark = null)
        {
            var scene = new Scene { Mark = mark };
            Add(scene);
            return scene;
        }
    }

    internal static class SceneExtensions
    {
        /// <summary>Plano que dura lo que se tarda en leer la frase.</summary>
        public static Scene Say(this Scene scene, Line line, Action<IStage> also = null)
        {
            float seconds = Reading.Seconds(line.Text);
            return scene.Shot(seconds, s =>
            {
                also?.Invoke(s);
                s.Say(line.Id, line.Speaker, line.Text, seconds);
            });
        }
    }
}
