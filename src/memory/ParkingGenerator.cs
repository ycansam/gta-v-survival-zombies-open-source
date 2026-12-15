using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA.Math;

namespace UltimoRefugio.Memory
{
    /// <summary>Reparte de una vez los coches de todo el mapa sobre las plazas del juego base.</summary>
    internal static class ParkingGenerator
    {
        private const float Cell = 60f;
        // Aparcamientos vacíos, a medias o casi llenos; en zonas olvidadas, llenos.
        private const int EmptyLots = 15, SparseLots = 55, SparseTaken = 30, PackedTaken = 75, ForgottenTaken = 85,
            BrokenPercent = 70;

        private static readonly string[] Civilian =
        {
            "asea", "asterope", "blista", "buffalo", "premier", "emperor", "ingot", "intruder", "sadler", "bison",
            "baller", "granger", "minivan", "stanier", "sultan", "prairie", "washington", "rebel", "felon", "dilettante",
        };

        /// <param name="plazas">Líneas "x;y;z;rumbo;modelo"; el modelo va vacío si vale cualquiera.</param>
        public static List<ParkedSlot> Generate(string plazas, ForgottenZones zones)
        {
            var cars = new List<ParkedSlot>();
            if (!File.Exists(plazas)) return cars;
            var lines = File.ReadAllLines(plazas);
            for (int i = 0; i < lines.Length; i++)
            {
                var p = lines[i].Split(';');
                if (p.Length != 5) continue;
                var at = new Vector3(Parse(p[0]), Parse(p[1]), Parse(p[2]));
                bool forgotten = zones.Contains(at);
                int cx = (int)Math.Floor(at.X / Cell), cy = (int)Math.Floor(at.Y / Cell);
                int lot = new Random(zones.Seed ^ cx * 92821 ^ cy * 68917).Next(100);
                int chance = forgotten ? ForgottenTaken
                    : lot < EmptyLots ? 0 : lot < EmptyLots + SparseLots ? SparseTaken : PackedTaken;
                var random = new Random(zones.Seed ^ i * 104729);
                if (random.Next(100) >= chance) continue;
                string model = p[4].Length > 0 ? p[4] : Civilian[random.Next(Civilian.Length)];
                bool broken = !forgotten && random.Next(100) < BrokenPercent;
                cars.Add(new ParkedSlot
                {
                    id = "g" + i, x = at.X, y = at.Y, z = at.Z, rumbo = Parse(p[3]), modelo = model,
                    estado = forgotten ? "intacto" : broken ? "roto" : "usado",
                    gasolina = forgotten ? random.Next(60, 100) : broken ? random.Next(0, 10) : random.Next(5, 40),
                });
            }
            return cars;
        }

        private static float Parse(string text) => float.Parse(text, CultureInfo.InvariantCulture);
    }
}
