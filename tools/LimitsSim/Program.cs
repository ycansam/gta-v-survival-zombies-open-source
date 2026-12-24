using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UltimoRefugio.Config;
using UltimoRefugio.EngineLimits;
using UltimoRefugio.EngineLimits.Stress;
using UltimoRefugio.Lighting;

namespace LimitsSim
{
    internal static class Program
    {
        private static int _checks, _failed;

        private static void Check(bool ok, string what)
        {
            _checks++;
            if (ok) return;
            _failed++;
            Console.WriteLine("FALLO: " + what);
        }

        private static byte[] Channel(uint sequence, uint used, uint failures)
        {
            var data = new byte[LimitsSnapshot.Size];
            void U32(int at, uint v) => BitConverter.GetBytes(v).CopyTo(data, at);
            U32(0, LimitsSnapshot.Magic); U32(4, 1); U32(8, LimitsSnapshot.Size); U32(12, sequence); U32(16, 1); U32(20, 1);
            BitConverter.GetBytes(5UL << 30).CopyTo(data, 24);
            U32(48, 478); U32(52, 1024); U32(56, 1024); U32(60, 1536);
            Encoding.UTF8.GetBytes("todo bien").CopyTo(data, 64);
            U32(256, 0xABCD); Encoding.UTF8.GetBytes("Object").CopyTo(data, 260);
            uint[] values = { 2300, 3300, 3300, used, used, failures, 64, 0 };
            for (int i = 0; i < values.Length; i++) U32(304 + i * 4, values[i]);
            return data;
        }

        private static int Main()
        {
            var s = LimitsSnapshot.Parse(Channel(2, 100, 0));
            Check(s != null && s.State == LimitsState.Active && s.Reason == "todo bien", "cabecera");
            Check(s.HeapOriginalMiB == 478 && s.HeapAppliedMiB == 1024 && s.StreamAppliedMiB == 1536 && s.PrivateBytes == 5UL << 30, "memoria");
            Check(s.Pools.Count == 1 && s.Pools[0].Name == "Object" && s.Pools[0].CapOriginal == 2300 && s.Pools[0].CapReal == 3300
                && s.Pools[0].Used == 100 && s.Pools[0].ItemSize == 64, "fila");
            Check(LimitsSnapshot.Parse(Channel(3, 0, 0)) == null, "secuencia impar");
            Check(LimitsSnapshot.Parse(new byte[LimitsSnapshot.Size]) == null, "sin magia");
            Check(LimitsSnapshot.Parse(new byte[10]) == null, "corto");

            var alerts = new LimitsAlerts();
            Check(alerts.Scan(s).Count() == 2, "primer aviso: estado y memoria");
            Check(!alerts.Scan(s).Any(), "sin repetir");
            Check(alerts.Scan(LimitsSnapshot.Parse(Channel(4, 3200, 1))).Count() == 2, "llena y fallo");

            CapsSettings.Parse(new string[0]);
            Check(CapsSettings.Get("peds_duro") == 205 && CapsSettings.Get("horda_tope") == 300 && CapsSettings.Get("vehiculos_max") == 120, "de serie");
            Check(CapsSettings.PropLimit(2300) == 1900 && CapsSettings.PropLimit(3300) == 2400, "objetos según reserva");
            Check(CapsSettings.PropLimit(2000) == 1700, "nunca junto al tope");
            Check(CapsSettings.DecorProps(2300) == 1000 && CapsSettings.DecorProps(3300) == 1300, "decorado según reserva");
            Check(CapsSettings.EntitiesFit(200, 120, 2400) && !CapsSettings.EntitiesFit(300, 200, 2600), "handles");
            CapsSettings.Parse(new[] { "peds_duro=9999 # alto", "etiqueta=perfil,alto", "nada=1", "vehiculos_max=x" });
            Check(CapsSettings.Get("peds_duro") == 340 && CapsSettings.Label == "perfil alto" && CapsSettings.Get("vehiculos_max") == 120, "lectura y recorte");
            var file = CapsSettings.DefaultFile().ToList();
            CapsSettings.Parse(file);
            Check(CapsSettings.Get("peds_duro") == 205 && CapsSettings.Label == "base", "ida y vuelta del ini");

            Check(StressPlan.Targets(StressKind.Peds, 120, 450, 256).SequenceEqual(new[] { 150, 200, 230, 250, 256 }), "escalones de peds");
            Check(StressPlan.Targets(StressKind.Props, 800, 2300, 4000).Max() == 2000, "objetos bajo la reserva");
            var cells = Enumerable.Range(0, 3000).Select(i => StressPlan.Offset(i, 1f, 4)).ToList();
            Check(cells.Distinct().Count() == cells.Count && cells.All(c => Math.Max(Math.Abs(c.X), Math.Abs(c.Y)) >= 5), "espiral sin repetir y centro libre");

            var frames = new FrameStats();
            for (int i = 1; i <= 100; i++) frames.Add(i);
            Check(frames.Percentile(95) == 95 && frames.Percentile(99) == 99 && frames.Max == 100 && frames.Mean == 50.5f, "percentiles");

            var rules = new StressRules();
            rules.Baseline(s);
            Check(rules.Reason(s, 20f, 100, 3000) == null, "sigue");
            Check(rules.Reason(s, 120f, 100, 3000) != null, "frametime");
            Check(rules.Reason(null, 20f, 3000, 3000) != null, "handles");
            Check(rules.Reason(LimitsSnapshot.Parse(Channel(2, 3200, 0)), 20f, 100, 3000).Contains("Object"), "reserva llena");
            Check(rules.Reason(LimitsSnapshot.Parse(Channel(2, 100, 2)), 20f, 100, 3000) != null, "fallo de reserva");

            var row = new StressRow { Label = "a,b", Reason = "x" };
            Check(row.Csv().Split(',').Length == StressRow.Header.Split(',').Length, "columnas del csv");

            var lamps = Enumerable.Range(0, 200).Select(i => (X: i * 10f, Id: (uint)(1000 - i))).ToList();
            var chosen = new List<(float X, uint Id)>();
            var split = new LightSplit<(float X, uint Id)>();
            split.Select(lamps, chosen, 48, 48, 96f, l => l.X, l => 0f, l => l.Id);
            Check(split.Near == 48 && split.Far == chosen.Count - 48 && split.Far > 0 && chosen.Distinct().Count() == chosen.Count, "reparto");
            Check(chosen.Skip(48).Select(l => (int)(l.X / 96f)).Distinct().Count() == split.Far, "una por celda");
            split.Select(lamps, chosen, 48, 0, 96f, l => l.X, l => 0f, l => l.Id);
            Check(chosen.Count == 48, "interior solo cercanas");

            Console.WriteLine($"{_checks} comprobaciones, {_failed} fallos");
            return _failed == 0 ? 0 : 1;
        }
    }
}
