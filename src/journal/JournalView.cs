using System.Collections.Generic;
using System.Drawing;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Journal
{
    /// <summary>Dibujo del registro: campaña a la izquierda, otros encargos a la derecha.</summary>
    internal static class JournalView
    {
        private const float X = 90f, Y = 60f, W = 1100f, H = 600f;
        private const float LeftW = 690f, RowH = 34f, SideH = 48f;
        private const int Rows = 9, SideRows = 9;

        public static void Draw(JournalData data)
        {
            UiKit.Panel(X, Y, W, H, "Misiones", data.Progress);
            Campaign(data, X + 14f, Y + 62f);
            Side(data.Side, X + 28f + LeftW, Y + 62f, W - LeftW - 42f);
            UiKit.Hint(InputGlyphs.Cancel, "Cerrar", X + 20f, Y + H - 34f);
        }

        private static void Campaign(JournalData data, float x, float y)
        {
            UiKit.Box(x, y, LeftW, 124f, "En curso");
            UiKit.Text(data.Heading, x + 12f, y + 30f, 0.45f, UiTheme.Accent);
            float line = y + 64f;
            foreach (var text in Wrap(data.Objective, 80, 2))
            {
                UiKit.Text(text, x + 12f, line, 0.34f, UiTheme.Text);
                line += 24f;
            }
            UiKit.Box(x, y + 134f, LeftW, Rows * RowH + 42f, "Campaña");
            for (int i = 0; i < data.Missions.Count && i < Rows * 2; i++)
            {
                var mission = data.Missions[i];
                float mx = x + 12f + i / Rows * (LeftW / 2f), my = y + 166f + i % Rows * RowH;
                bool current = mission.State == MissionState.Current;
                var color = mission.State == MissionState.Done ? UiTheme.Good : current ? UiTheme.Accent : UiTheme.Muted;
                if (current) UiKit.Rect(mx - 6f, my - 2f, LeftW / 2f - 12f, RowH - 4f, Color.FromArgb(40, UiTheme.Accent));
                UiKit.Rect(mx, my + 8f, 8f, 8f, mission.State == MissionState.Locked ? UiTheme.Line : color);
                UiKit.Text(mission.Label, mx + 18f, my + 2f, 0.32f, color);
            }
        }

        private static void Side(List<SideLine> side, float x, float y, float w)
        {
            UiKit.Box(x, y, w, 134f + Rows * RowH + 42f, "Otros encargos");
            if (side.Count == 0) UiKit.Text("Nada pendiente.", x + 12f, y + 34f, 0.34f, UiTheme.Muted);
            float row = y + 32f;
            for (int i = 0; i < side.Count && i < SideRows; i++, row += SideH)
            {
                var item = side[i];
                UiKit.Text(item.Title, x + 12f, row, 0.36f, item.Done ? UiTheme.Muted : UiTheme.Text);
                UiKit.Text(item.Detail, x + 12f, row + 22f, 0.28f, item.Done ? UiTheme.Good : UiTheme.Muted);
            }
            if (side.Count > SideRows) UiKit.Text("y " + (side.Count - SideRows) + " más", x + 12f, row, 0.3f, UiTheme.Muted);
        }

        private static List<string> Wrap(string text, int width, int max)
        {
            var lines = new List<string> { "" };
            foreach (var word in (text ?? "").Split(' '))
            {
                if (lines[lines.Count - 1].Length + word.Length >= width && lines.Count < max) lines.Add("");
                lines[lines.Count - 1] += word + " ";
            }
            return lines;
        }
    }
}
