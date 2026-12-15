using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Spawning
{
    /// <summary>Apoya en el suelo cada objeto creado por el mod, con el método del propio juego.</summary>
    internal static class PropKeeper
    {
        // Varias pasadas: la primera puede medir contra un suelo aún a medio cargar.
        private const int PerSweep = 60, Passes = 3, PassGapMs = 2500;

        // Su caja baja mucho más que lo que se ve: apoyar la caja los deja en el aire.
        // Valor: altura del origen sobre el suelo, ajustable en el juego (RePág / AvPág).
        private static readonly Dictionary<string, float> Lift = new Dictionary<string, float>
        {
            ["prop_skid_tent_01"] = 0.6f, ["prop_skid_tent_02"] = 0.6f, ["prop_skid_tent_03"] = 0.6f, ["prop_skid_tent_01b"] = 0.6f,
            ["prop_beach_fire"] = 0.3f,
        };
        private static string _liftPath;

        public static void LoadHeights(string path)
        {
            _liftPath = path;
            if (!File.Exists(path)) return;
            foreach (var parts in File.ReadAllLines(path).Select(l => l.Split('=')))
                if (parts.Length == 2 && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
                    Lift[parts[0]] = value;
        }

        /// <summary>Sube o baja el modelo ajustable más cercano, y todos los iguales.</summary>
        public static string Nudge(Vector3 around, float delta)
        {
            var near = All.Where(i => i.Prop.Exists() && Lift.ContainsKey(i.Name)
                    && i.Prop.Position.DistanceTo2D(around) < 8f)
                .OrderBy(i => i.Prop.Position.DistanceTo2D(around)).FirstOrDefault();
            if (near == null) return "Acércate a una tienda u hoguera.";
            Lift[near.Name] += delta;
            foreach (var item in All.Where(i => i.Name == near.Name && i.Prop.Exists()))
                item.Prop.PositionNoOffset = item.Prop.Position + new Vector3(0f, 0f, delta);
            File.WriteAllLines(_liftPath, Lift.Select(p => p.Key + "=" + p.Value.ToString("0.00", CultureInfo.InvariantCulture)).ToArray());
            return $"Altura de {near.Name}: {Lift[near.Name]:0.00} m";
        }

        private sealed class Item
        {
            public Prop Prop;
            public string Name;
            public int Passes, NextAt;
        }

        private static readonly Queue<Item> Pending = new Queue<Item>();
        private static readonly List<Item> All = new List<Item>();

        public static void Watch(Prop prop, string name)
        {
            var item = new Item { Prop = prop, Name = name };
            Pending.Enqueue(item);
            All.Add(item);
        }

        public static void Sweep()
        {
            for (int i = Math.Min(PerSweep, Pending.Count); i > 0; i--)
            {
                var item = Pending.Dequeue();
                if (!item.Prop.Exists()) continue;
                if (Game.GameTime >= item.NextAt && Ground(item.Prop.Position) != 0f)
                {
                    Place(item);
                    item.Prop.IsPositionFrozen = true;
                    item.NextAt = Game.GameTime + PassGapMs;
                    item.Passes++;
                }
                if (item.Passes < Passes) Pending.Enqueue(item);
            }
        }

        private static void Place(Item item)
        {
            var before = item.Prop.Position;
            Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, item.Prop);
            var after = item.Prop.Position;
            // Un salto de varios metros es un fallo del juego: se deja donde estaba.
            if (Math.Abs(after.Z - before.Z) > 4f) item.Prop.PositionNoOffset = before;
            else if (Lift.TryGetValue(item.Name, out float lift))
            {
                var min = new OutputArgument();
                var max = new OutputArgument();
                Function.Call(Hash.GET_MODEL_DIMENSIONS, item.Prop.Model.Hash, min, max);
                item.Prop.PositionNoOffset = new Vector3(after.X, after.Y, after.Z + min.GetResult<Vector3>().Z + lift);
            }
        }

        /// <summary>Medidas de los objetos cercanos, para diagnosticar los que se vean mal.</summary>
        public static void Report(Vector3 around, string path)
        {
            All.RemoveAll(i => !i.Prop.Exists());
            var lines = All.Where(i => i.Prop.Position.DistanceTo2D(around) < 30f).Select(i =>
            {
                var at = i.Prop.Position;
                var min = new OutputArgument();
                var max = new OutputArgument();
                Function.Call(Hash.GET_MODEL_DIMENSIONS, i.Prop.Model.Hash, min, max);
                return string.Format(CultureInfo.InvariantCulture,
                    "{0} dist={1:0} origen={2:0.00} caja={3:0.00}..{4:0.00} suelo={5:0.00} alturaJuego={6:0.00} pasadas={7}",
                    i.Name, at.DistanceTo2D(around), at.Z, min.GetResult<Vector3>().Z, max.GetResult<Vector3>().Z,
                    Ground(at), i.Prop.HeightAboveGround, i.Passes);
            });
            try { File.WriteAllLines(path, lines.ToArray()); }
            catch (IOException) { }
        }

        private static float Ground(Vector3 at) => World.GetGroundHeight(at + new Vector3(0f, 0f, 2f));
    }
}
