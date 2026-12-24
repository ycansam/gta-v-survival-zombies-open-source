using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Config;
using UltimoRefugio.Events.Bandits.Census;

namespace ActionSim
{
    internal static class BanditChecks
    {
        private static BanditCensus Census(int seed) => new BanditCensus(BanditSites.All, new Random(seed), _ => seed % 4);

        private static float Gap(float ax, float ay, float bx, float by) =>
            (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        public static void Run(Action<bool, string> check)
        {
            Spread(check);
            Deaths(check);
            SaveAndLoad(check);
            Bodies(check);
        }

        private static void Spread(Action<bool, string> check)
        {
            var failures = new List<string>();
            for (int seed = 0; seed < 500; seed++)
            {
                var census = Census(seed);
                var site = BanditSites.All[seed % BanditSites.All.Length];
                census.Populate(site.X, site.Y);
                var groups = census.Groups;
                if (census.Total < BanditSettings.Population - 1 || census.Total > BanditSettings.Population) failures.Add($"total {census.Total}");
                if (groups.Any(g => g.Size < BanditSettings.GroupMin || g.Size > BanditSettings.GroupMax)) failures.Add("tamaño");
                if (groups.Any(g => Gap(g.X, g.Y, site.X, site.Y) < BanditSettings.InitialMinDistance)) failures.Add("junto al jugador");
                if (groups.Any(a => groups.Any(b => a != b && Gap(a.X, a.Y, b.X, b.Y) < BanditSettings.GroupSeparation))) failures.Add("apelotonados");
                // Repartidos: hay grupos en la ciudad y en el condado.
                if (!groups.Any(g => g.Y < 1000f) || !groups.Any(g => g.Y > 2000f)) failures.Add("todos en la misma mitad");
            }
            check(failures.Count == 0, "reparto de bandidos: " + string.Join(", ", failures.Distinct()) + $" ({failures.Count})");
        }

        private static void Deaths(Action<bool, string> check)
        {
            var census = Census(7);
            census.Populate(0f, 0f);
            var first = census.Groups[0];
            int before = census.Total, size = first.Size;
            census.Report(first, 0);
            census.Populate(0f, 0f);
            census.Clear();
            check(before - size < before && census.Total == 0, "vaciar el censo");

            census.Populate(0f, 0f);
            foreach (var group in census.Groups.ToList()) census.Report(group, 0);
            check(census.Total == 0 && !census.Refill(1000, 0f, 0f), "los muertos no vuelven al instante");
            check(!census.Refill(BanditSettings.RefillMs, 0f, 0f), "la reposición respeta el intervalo");
            check(census.Refill(1000 + BanditSettings.RefillMs, 0f, 0f) && census.Groups.Count == 1, "llega un solo grupo");
            check(Gap(census.Groups[0].X, census.Groups[0].Y, 0f, 0f) >= BanditSettings.RefillMinDistance, "el grupo nuevo llega lejos");
            for (int i = 2; i < 60; i++) census.Refill(1000 + i * BanditSettings.RefillMs, 0f, 0f);
            check(census.Total >= BanditSettings.Population - 1 && census.Total <= BanditSettings.Population,
                $"la reposición no pasa del total ({census.Total})");
        }

        private static void SaveAndLoad(Action<bool, string> check)
        {
            var census = Census(3);
            check(BanditCensusCodec.Write(census) == "", "sin repartir no se escribe censo");
            census.Populate(0f, 0f);
            var group = census.Groups[0];
            census.Report(group, 1);
            census.Report(census.Groups[1], 0);
            group.Live = true;
            string text = BanditCensusCodec.Write(census);
            var copy = Census(9);
            check(BanditCensusCodec.Read(copy, text.Split(',')), "el censo se lee");
            check(BanditCensusCodec.Write(copy) == text && copy.Total == census.Total && copy.Groups.Count == census.Groups.Count, "ida y vuelta del censo");
            check(copy.Find(group.Id).Size == 1 && !copy.Find(group.Id).Live, "los caídos siguen caídos y nadie carga con cuerpo");
            check(BanditCensusCodec.Read(copy, text.Split(',')) && copy.Groups.Count == census.Groups.Count, "cargar dos veces no duplica");
            foreach (var each in census.Groups.ToList()) census.Report(each, 0);
            check(BanditCensusCodec.Read(copy, BanditCensusCodec.Write(census).Split(',')) && copy.Ready && copy.Total == 0, "todos muertos se guarda como tal");
            check(!BanditCensusCodec.Read(copy, new string[0]) && !copy.Ready, "partida antigua: queda por repartir");
            census.Refill(5000, 0f, 0f);
            var resumed = Census(4);
            resumed.Ready = true;
            resumed.Resume(100, census.RefillIn(5000));
            check(!resumed.Refill(101, 0f, 0f) && resumed.Refill(100 + BanditSettings.RefillMs, 0f, 0f), "la espera se conserva al cargar");
        }

        private static void Bodies(Action<bool, string> check)
        {
            check(Materialization.Allowed(230f, true, 0), "a lo lejos puede aparecer");
            check(!Materialization.Allowed(150f, true, 0) && Materialization.Allowed(150f, false, 0), "cerca solo sin mirar");
            check(!Materialization.Allowed(60f, false, 0) && !Materialization.Allowed(300f, false, 0), "ni encima ni fuera de alcance");
            check(!Materialization.Allowed(230f, false, BanditSettings.NearGroups)
                && Materialization.Allowed(140f, false, BanditSettings.NearGroups), "no más grupos cerca salvo que se meta");
        }
    }
}
