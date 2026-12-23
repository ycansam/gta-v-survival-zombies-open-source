using System;
using System.Drawing;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Events
{
    /// <summary>Etiqueta flotante del nido, visible de lejos: nombre, barra de progreso y estado.</summary>
    internal static class NestLabel
    {
        public static void Draw(Vector3 at, float distance, string title, string state, float fraction, Color accent)
        {
            if (!UiKit.Project(at + new GTA.Math.Vector3(0f, 0f, 2.6f), out float sx, out float sy)) return;
            float k = Math.Max(0.6f, Math.Min(1f, 1.2f - distance / 200f));
            float w = 170f * k, h = 46f * k, left = sx - w / 2f, top = sy - h;
            UiKit.Rect(left - 2f, top - 2f, w + 4f, h + 4f, UiTheme.Shadow);
            UiKit.Rect(left, top, w, h, UiTheme.Panel);
            UiKit.Rect(left, top, 4f * k, h, accent);
            UiKit.Text(title, left + 12f * k, top + 4f * k, 0.36f * k, UiTheme.Text, GTA.UI.Alignment.Left, true);
            UiKit.Bar(left + 12f * k, top + 22f * k, w - 22f * k, 5f * k, fraction, accent);
            UiKit.Text(state, left + 12f * k, top + 29f * k, 0.28f * k, UiTheme.Muted);
        }
    }
}
