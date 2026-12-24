using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;
using UltimoRefugio.Ui;

namespace UltimoRefugio.EngineLimits.Diagnostics
{
    /// <summary>Panel no modal con la ocupación de las reservas, la memoria y los avisos.</summary>
    internal sealed class LimitsPanel
    {
        private const int Pools = 14, MemoryEveryMs = 2000;
        private const float X = 16f, Y = 90f, Width = 520f, RowH = 20f;
        private bool _open;
        private int _memoryAt;
        private long _private;

        public void Toggle() => _open = !_open;

        public void Draw()
        {
            if (!_open || UiModal.Open) return;
            var rows = Rows().ToList();
            UiKit.Panel(X, Y, Width, 60f + rows.Count * RowH, "Límites", "Diagnóstico");
            float y = Y + 56f;
            foreach (var (text, alert) in rows)
            {
                UiKit.Text(text, X + 14f, y, 0.28f, alert ? UiTheme.Bad : UiTheme.Text);
                y += RowH;
            }
        }

        private IEnumerable<(string Text, bool Alert)> Rows()
        {
            yield return Entity("Personajes", World.PedCount, World.PedCapacity);
            yield return Entity("Vehículos", World.VehicleCount, World.VehicleCapacity);
            yield return Entity("Objetos", World.PropCount, World.PropCapacity);
            yield return ($"Topes del mod: peds {CapsSettings.Get("peds_duro")} · veh {CapsSettings.Get("vehiculos_max")} · obj {PropBudget.Limit}", false);
            var snapshot = LimitsStatus.Current;
            if (snapshot == null)
            {
                yield return ($"Sin plugin ASI · memoria {LimitsText.Gb((ulong)PrivateBytes())} GB", false);
                yield break;
            }
            yield return ("Plugin: " + LimitsText.State(snapshot.State) + " " + snapshot.Reason, snapshot.State == LimitsState.SafeMode);
            yield return (LimitsText.Memory(snapshot), snapshot.VramBudget > 0 && snapshot.VramUsed > snapshot.VramBudget);
            foreach (var pool in snapshot.Pools.OrderByDescending(p => p.Percent).Take(Pools))
                yield return (LimitsText.Pool(pool), pool.Percent >= LimitsAlerts.FullPercent || pool.Failures > 0);
            foreach (string alert in LimitsStatus.RecentAlerts) yield return (alert, true);
        }

        private static (string, bool) Entity(string name, int used, int capacity) =>
            ($"{name}: {used}/{capacity}", capacity > 0 && used * 100 >= capacity * LimitsAlerts.FullPercent);

        private long PrivateBytes()
        {
            if (Game.GameTime < _memoryAt) return _private;
            _memoryAt = Game.GameTime + MemoryEveryMs;
            using (var process = System.Diagnostics.Process.GetCurrentProcess()) _private = process.PrivateMemorySize64;
            return _private;
        }
    }
}
