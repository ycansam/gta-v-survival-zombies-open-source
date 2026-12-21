using System.Collections.Generic;
using GTA;
using GTA.Native;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Scenario
{
    /// <summary>
    /// Protege las motos de escenario al crearlas: congeladas e inmunes a explosión, fuego y colisión unos segundos,
    /// hasta que el suelo y la física se asientan. Después las suelta y, hasta los 20 s, anota en la traza si una explota o arde.
    /// </summary>
    internal static class BikeSettle
    {
        private const int ProtectMs = 3000, WatchMs = 20000;

        private sealed class Tracked { public Vehicle Bike; public int Born; public bool Released; }

        private static readonly List<Tracked> Bikes = new List<Tracked>();

        public static void Begin(Vehicle bike)
        {
            bike.IsPositionFrozen = true;
            Proof(bike, true);
            Bikes.Add(new Tracked { Bike = bike, Born = Game.GameTime });
        }

        public static void Update()
        {
            for (int i = Bikes.Count - 1; i >= 0; i--)
            {
                var t = Bikes[i];
                if (!t.Bike.Exists()) { Bikes.RemoveAt(i); continue; }
                int age = Game.GameTime - t.Born;
                if (!t.Released && age >= ProtectMs) { t.Released = true; t.Bike.IsPositionFrozen = false; Proof(t.Bike, false); }
                if (t.Released && (t.Bike.IsOnFire || t.Bike.IsDead || t.Bike.PetrolTankHealth < 0f || t.Bike.EngineHealth < -100f))
                {
                    StuckLog.Trace("moto de escenario arde/explota a los " + age + " ms: " + t.Bike.Model.Hash + " en " + t.Bike.Position
                        + " motor=" + t.Bike.EngineHealth + " deposito=" + t.Bike.PetrolTankHealth + " carroceria=" + t.Bike.BodyHealth);
                    Bikes.RemoveAt(i);
                    continue;
                }
                if (age > WatchMs) Bikes.RemoveAt(i);
            }
        }

        public static bool IsHeld(Vehicle bike) => Bikes.Exists(t => t.Bike == bike && !t.Released);

        public static void Clear() => Bikes.Clear();

        // Explosiones, fuego y colisión (bits 1, 2 y 4 de proofs).
        private static void Proof(Vehicle bike, bool on)
        {
            Function.Call(Hash.SET_ENTITY_PROOFS, bike, false, on, on, on, false, false, false, false);
        }
    }
}
