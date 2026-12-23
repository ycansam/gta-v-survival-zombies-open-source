using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UltimoRefugio.Campaign;

namespace CampaignSim
{
    /// <summary>Comprobaciones del guion que el recorrido automático no ve.</summary>
    internal static class Audits
    {
        public static void Visible(Step step, FakeStage stage, string where, List<string> errors)
        {
            if (step == null || step is Do || step is Talk || step is Wait || step is Ride || step is Scene) return;
            if (!stage.HasObjective) errors.Add($"{where} ({step.GetType().Name}): paso jugable sin objetivo");
            if (!stage.HasMarker) errors.Add($"{where} ({step.GetType().Name}): paso jugable sin marcador");
        }

        public static void Script(Mission[] missions, List<string> errors)
        {
            var roads = Roads();
            foreach (var mission in missions)
            {
                for (int i = 0; i < mission.Steps.Count; i++)
                {
                    var step = mission.Steps[i];
                    string where = $"misión {mission.Number}, paso {i}";
                    if (step is Go go) Road(roads, go.To, go.Radius + 15f, where + " (Go)", errors);
                    if (step is Ride ride) Road(roads, ride.To, 30f + 15f, where + " (Ride)", errors);
                    if (step is Tail tail) Road(roads, tail.To, 25f + 15f, where + " (Tail)", errors);
                    if (step is Do order)
                    {
                        var probe = Probe();
                        order.Enter(probe);
                        if (probe.Firearms > 1) errors.Add($"{where}: dos armas de fuego en la misma orden");
                        Vehicles(roads, probe, where, errors);
                    }
                    if (step.Resume is Spot resume) Crowded(mission, i, resume, where, errors);
                }
                var setup = Probe();
                mission.Setup?.Invoke(setup);
                Vehicles(roads, setup, $"misión {mission.Number}", errors);
            }
        }

        /// <summary>Los puntos que se pisan dentro de un edificio caen junto a los muebles de su interior (mlo.txt, sin rotación).</summary>
        public static void Interiors(List<string> errors)
        {
            var inside = new (string Mission, Spot At, string Mlo)[]
            {
                ("1-2", Places.Sofa, "v_franklins"), ("1-2", Places.Living, "v_franklins"), ("1-2", Places.Kitchen, "v_franklins"),
                ("5", Places.Market, "v_shop_247"), ("6", Places.Sheriff, "v_sheriff"), ("7", Places.Hospital, "v_hospital"),
                ("12", Places.ConvoyPost, "v_shop_247"),
                ("13-15", Places.LabOffice, "v_lab"), ("13-15", Places.LabWard, "v_lab"), ("13-15", Places.LabCell, "v_lab"),
            };
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder != null && !File.Exists(Path.Combine(folder.FullName, "data", "interiores", "mlo.txt"))) folder = folder.Parent;
            if (folder == null) throw new FileNotFoundException("data/interiores/mlo.txt");
            var lines = File.ReadLines(Path.Combine(folder.FullName, "data", "interiores", "mlo.txt")).Select(l => l.Split('|')).ToList();
            float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
            (float X, float Y) Point(string text) => (Number(text.Split(';')[0]), Number(text.Split(';')[1]));
            var furniture = lines.Where(f => f[0] == "P").ToLookup(f => f[1], f => Point(f[5]));
            foreach (var (mission, at, mlo) in inside)
            {
                var hashes = new HashSet<string>(lines.Where(f => f[0] == "T" && f[2] == mlo).Select(f => f[1]));
                bool near = lines.Where(f => f[0] == "I" && hashes.Contains(f[1])).Any(i =>
                    furniture[i[1]].Any(p => at.Flat(new Spot(Point(i[3]).X + p.X, Point(i[3]).Y + p.Y, at.Z)) <= 12f));
                if (!near) errors.Add($"misión {mission}: ({at.X:0},{at.Y:0}) no cae dentro de {mlo}");
            }
            var table = File.ReadAllText(Path.Combine(folder.FullName, "src", "enterables", "EnterableTable.cs"));
            var door = System.Text.RegularExpressions.Regex.Match(table, @"""poli_sandy""[^\n]*?Police,\s*(-?[\d.]+)f,\s*(-?[\d.]+)f");
            if (!door.Success) errors.Add("no se lee la puerta de poli_sandy");
            else if (Places.Sheriff.Flat(new Spot(Number(door.Groups[1].Value), Number(door.Groups[2].Value), 0f)) <= 4f)
                errors.Add("misión 6: la radio se coge a través de la puerta de la comisaría");
        }

        // El helicóptero no va por la calle.
        private static void Vehicles(List<Spot> roads, FakeStage stage, string where, List<string> errors)
        {
            foreach (var vehicle in stage.Vehicles.Where(v => v.Id != "helo"))
                // La furgo de Daniel sale de una plaza de aparcamiento del juego (data/plazas.txt), a 14 m de la calle.
                Road(roads, vehicle.At, vehicle.At.Flat(Places.RescueCar) < 1f ? 15f : 12f, $"{where} (vehículo {vehicle.Id})", errors);
        }

        // Al reanudar se rehacen las órdenes anteriores y la del propio punto.
        private static void Crowded(Mission mission, int index, Spot resume, string where, List<string> errors)
        {
            var probe = Probe();
            for (int j = 0; j <= index; j++)
                if (mission.Steps[j].Replay) mission.Steps[j].Enter(probe);
            foreach (var group in probe.Groupings.Where(g => g.At.Flat(resume) < 12f))
                errors.Add($"{where}: el grupo '{group.Id}' reaparece a {group.At.Flat(resume):0.0} m al reanudar");
        }

        private static FakeStage Probe() => new FakeStage(new List<string>(), new HashSet<string>());

        // Antena e interiores (casa, hospital, laboratorio): no tienen por qué dar a una calle.
        private static bool Exempt(Spot at) =>
            at.Flat(new Spot(752f, 1273f, 0f)) < 10f
            || at.X > -20.8f && at.X < -8f && at.Y > -1442.9f && at.Y < -1426.9f
            || at.Flat(new Spot(298.6f, -584.5f, 0f)) < 8f
            || new[] { new Spot(3608f, 3718f, 0f), new Spot(3560f, 3674f, 0f), new Spot(3532f, 3668f, 0f) }.Any(p => at.Flat(p) < 15f);

        private static void Road(List<Spot> roads, Spot at, float reach, string where, List<string> errors)
        {
            if (roads.Count == 0 || Exempt(at)) return;
            float near = roads.Min(node => node.Flat(at));
            if (near > reach) errors.Add($"{where}: ({at.X:0},{at.Y:0}) está a {near:0} m de la calle (máximo {reach:0})");
        }

        private static List<Spot> Roads()
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder != null && !File.Exists(Path.Combine(folder.FullName, "data", "carreteras.txt"))) folder = folder.Parent;
            if (folder == null) throw new FileNotFoundException("data/carreteras.txt");
            float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
            return File.ReadLines(Path.Combine(folder.FullName, "data", "carreteras.txt"))
                .Select(line => line.Split(';')).Where(p => p.Length >= 3)
                .Select(p => new Spot(Number(p[0]), Number(p[1]), Number(p[2]))).ToList();
        }
    }
}
