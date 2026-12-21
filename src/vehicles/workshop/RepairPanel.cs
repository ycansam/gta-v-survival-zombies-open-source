using System.Drawing;
using GTA.Math;
using GTA.UI;
using UltimoRefugio.Bag;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Panel sobre el motor con lo que hace falta para repararlo, lo que se tiene y el progreso.</summary>
    internal sealed class RepairPanel
    {
        private const float Width = 190f, HeaderH = 24f, RowH = 22f, FooterH = 26f, Margin = 12f;

        private readonly Inventory _inventory;

        public RepairPanel(Inventory inventory) => _inventory = inventory;

        /// <param name="enginePoint">Punto del motor; se ancla encima de él si se ve.</param>
        /// <param name="fallback">Centro del vehículo + 1 m: ancla alternativa si el motor no se proyecta.</param>
        /// <param name="progress">De 0 a 1 mientras se repara; negativo si no se está reparando.</param>
        /// <param name="inEngineZone">Si el jugador está junto al motor (si no, solo se informa).</param>
        public void Draw(Vector3 enginePoint, Vector3 fallback, float distance, RepairNeeds needs, float enginePercent,
            bool inEngineZone, bool affordable, float progress, int armor = -1)
        {
            float fade = WorldPanel.Fade(distance);
            if (!WorldPanel.Visible(fade)) return;
            // Ancla: motor, si no centro del coche, si no un lado de la pantalla junto al jugador.
            if (!WorldPanel.Project(enginePoint + new Vector3(0f, 0f, 0.6f), out float sx, out float sy)
                && !WorldPanel.Project(fallback, out sx, out sy))
            {
                sx = 880f;
                sy = 420f;
            }
            float k = WorldPanel.Scale(distance);
            bool good = needs.Level == RepairLevel.None;
            int rows = (good ? 1 : needs.Parts.Count) + (armor >= 0 ? 1 : 0);
            float w = Width * k, h = (HeaderH + RowH * rows + FooterH) * k;
            float left = WorldPanel.Clamp(sx - w / 2f, Margin, 1280f - Margin - w);
            float top = WorldPanel.Clamp(sy - h - 8f, Margin, 720f - Margin - h);

            UiKit.Rect(left, top, w, h, WorldPanel.Tint(UiTheme.Panel, fade));
            UiKit.Rect(left, top, w, HeaderH * k, WorldPanel.Tint(UiTheme.Panel2, fade));
            UiKit.Rect(left, top + (HeaderH - 2f) * k, 50f * k, 2f * k, WorldPanel.Tint(UiTheme.Accent, fade));
            string title = (good ? "MOTOR" : "MOTOR · " + needs.LevelName) + " " + enginePercent.ToString("0") + " %";
            UiKit.Text(title, left + 8f * k, top + 4f * k, 0.32f * k,
                WorldPanel.Tint(enginePercent < 65f ? UiTheme.Bad : UiTheme.Text, fade), bold: true);

            float y = top + HeaderH * k;
            if (armor >= 0)
            {
                UiKit.Text("Blindaje", left + 8f * k, y + 4f * k, 0.28f * k, WorldPanel.Tint(UiTheme.Text, fade));
                UiKit.Text(armor + " %", left + w - 8f * k, y + 4f * k, 0.28f * k, WorldPanel.Tint(armor > 0 ? UiTheme.Accent : UiTheme.Muted, fade), Alignment.Right);
                y += RowH * k;
            }
            if (good)
                UiKit.Text("En buen estado", left + 8f * k, y + 4f * k, 0.3f * k, WorldPanel.Tint(UiTheme.Good, fade));
            else
                foreach (var part in needs.Parts) { DrawRow(part, left, y, w, k, fade); y += RowH * k; }
            if (good) y += RowH * k;
            DrawFooter(left, y, w, k, fade, good, inEngineZone, affordable, progress);
        }

        private void DrawRow(RepairPart part, float left, float y, float w, float k, float fade)
        {
            var def = ItemCatalog.Get(part.Id);
            int have = _inventory.Slots.Count(part.Id);
            bool enough = have >= part.Count;
            ItemGlyphs.Icon(part.Id, def?.Category ?? ItemCategory.Mechanical, left + 6f * k, y + 2f * k, 18f * k, UiTheme.Text, (int)(255 * fade));
            UiKit.Text(def?.Name ?? part.Id, left + 28f * k, y + 4f * k, 0.28f * k, WorldPanel.Tint(UiTheme.Text, fade));
            UiKit.Text(have + "/" + part.Count, left + w - 8f * k, y + 4f * k, 0.28f * k,
                WorldPanel.Tint(enough ? UiTheme.Good : UiTheme.Bad, fade), Alignment.Right);
        }

        private static void DrawFooter(float left, float y, float w, float k, float fade, bool good,
            bool inEngineZone, bool affordable, float progress)
        {
            if (progress >= 0f)
            {
                UiKit.Rect(left + 8f * k, y + 10f * k, w - 16f * k, 5f * k, WorldPanel.Tint(Color.FromArgb(200, 12, 14, 18), fade));
                UiKit.Rect(left + 8f * k, y + 10f * k, (w - 16f * k) * System.Math.Min(1f, progress), 5f * k, WorldPanel.Tint(UiTheme.Accent, fade));
                return;
            }
            if (good || !inEngineZone) return;
            string key = InputGlyphs.Interact, icon = InputGlyphs.InteractIcon;
            float keyWidth = (icon != null ? 20f : 10f + key.Length * 7f) * k;
            UiKit.Rect(left + 8f * k, y + 3f * k, keyWidth, 20f * k, WorldPanel.Tint(UiTheme.Accent, fade));
            var dark = WorldPanel.Tint(Color.FromArgb(255, 16, 19, 25), fade);
            if (icon == null || !UiKit.Sprite(icon, left + 8f * k + (keyWidth - 18f * k) / 2f, y + 4f * k, 18f * k, 18f * k, dark))
                UiKit.Text(key, left + 8f * k + keyWidth / 2f, y + 6f * k, 0.28f * k, dark, Alignment.Center, true);
            UiKit.Text(affordable ? "Reparar" : "Faltan piezas", left + 8f * k + keyWidth + 8f * k, y + 6f * k, 0.3f * k,
                WorldPanel.Tint(affordable ? UiTheme.Text : UiTheme.Bad, fade));
        }
    }
}
