using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Scenario
{
    /// <summary>Levanta muros pieza a pieza según el tamaño de cada objeto, sin huecos ni solapes.</summary>
    internal static class WallBuilder
    {
        private const string Filler = "prop_mb_sandblock_01";

        public static void Line(List<Prop> props, Vector3 from, Vector3 to, string[] pieces, int seed = 0)
        {
            var direction = to - from;
            float total = direction.Length();
            direction.Normalize();
            float angle = (float)(Math.Atan2(direction.Y, direction.X) * 180.0 / Math.PI);
            float cursor = 0f;
            for (int i = seed; cursor < total - 0.6f && i < seed + 80; i++)
            {
                string name = pieces[i % pieces.Length];
                // Si la pieza no existe o no cabe en lo que queda, se remata con sacos.
                if (!Measure(name, out float length, out bool sideways) || cursor + length > total + 0.8f)
                {
                    name = Filler;
                    if (!Measure(name, out length, out sideways)) return;
                }
                var point = from + direction * (cursor + length / 2f);
                cursor += length;
                if (point.DistanceTo2D(Game.Player.Character.Position) < length / 2f + 2f) continue;
                Place(props, name, point, sideways ? angle - 90f : angle);
            }
        }

        /// <summary>Cierra el tramo sin dejar un hueco: las piezas se solapan si hace falta.</summary>
        public static void Seal(List<Prop> props, Vector3 from, Vector3 to, string name,
            List<(string Name, Vector3 At, float Heading)> pending = null)
        {
            if (!Measure(name, out float length, out bool sideways)) return;
            var direction = to - from;
            float total = direction.Length();
            direction.Normalize();
            float angle = (float)(Math.Atan2(direction.Y, direction.X) * 180.0 / Math.PI);
            int count = Math.Max(1, (int)Math.Ceiling(total / length));
            for (int i = 0; i < count; i++)
            {
                // La primera y la última quedan a ras de los extremos.
                float along = count == 1 ? total / 2f : length / 2f + i * (total - length) / (count - 1);
                Put(props, name, from + direction * along, sideways ? angle - 90f : angle, pending);
            }
        }

        /// <summary>Como <see cref="Seal"/>, alternando piezas algo torcidas y montadas unas en otras.</summary>
        public static void SealMixed(List<Prop> props, Vector3 from, Vector3 to, string[] pieces, int seed,
            List<(string Name, Vector3 At, float Heading)> pending, float overlap, Func<Vector3, bool> skip = null)
        {
            var direction = to - from;
            float total = direction.Length();
            direction.Normalize();
            float angle = (float)(Math.Atan2(direction.Y, direction.X) * 180.0 / Math.PI);
            float cursor = 0f;
            for (int i = 0; i < 80 && cursor < total; i++)
            {
                if (!Fitting(pieces, seed + i, total - cursor, out var name, out float length, out bool sideways)) return;
                float along = Math.Max(length / 2f, Math.Min(cursor + length / 2f, total - length / 2f));
                var point = from + direction * along;
                bool end = cursor == 0f || cursor + length >= total;
                // Torcidas, pero siempre igual en el mismo sitio.
                float twist = end ? 0f : (float)Math.Sin(point.X * 12.9898 + point.Y * 78.233) * 6f;
                if (skip == null || !skip(point)) Put(props, name, point, (sideways ? angle - 90f : angle) + twist, pending);
                if (cursor + length >= total) break;
                cursor += length * overlap;
            }
        }

        // La siguiente que quepa en lo que queda, para que nada asome hasta la entrada; si ninguna, la menor.
        private static bool Fitting(string[] pieces, int first, float room, out string name, out float length,
            out bool sideways)
        {
            name = null;
            length = float.MaxValue;
            sideways = false;
            for (int i = 0; i < pieces.Length; i++)
            {
                string candidate = pieces[(first + i) % pieces.Length];
                if (!Measure(candidate, out float size, out bool turned) || size >= length && size > room + 0.6f) continue;
                name = candidate;
                length = size;
                sideways = turned;
                if (size <= room + 0.6f) break;
            }
            return name != null;
        }

        /// <summary>Una pieza alargada puesta en la dirección dada.</summary>
        public static void Lengthwise(List<Prop> props, string name, Vector3 point, Vector3 direction,
            List<(string Name, Vector3 At, float Heading)> pending)
        {
            if (!Measure(name, out _, out bool sideways)) return;
            float angle = (float)(Math.Atan2(direction.Y, direction.X) * 180.0 / Math.PI);
            Put(props, name, point, sideways ? angle - 90f : angle, pending);
        }

        /// <summary>Ancho de una pieza: su lado corto.</summary>
        public static float Width(string name)
        {
            var model = new Model(name);
            if (!model.IsValid || !model.Request(500)) return 3f;
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, model.Hash, min, max);
            var size = max.GetResult<Vector3>() - min.GetResult<Vector3>();
            return Math.Min(size.X, size.Y);
        }

        /// <summary>Falso mientras algún modelo existente no haya cargado: mejor esperar que dejar huecos.</summary>
        public static bool Ready(IEnumerable<string> names)
        {
            bool ready = true;
            foreach (var name in names)
            {
                var model = new Model(name);
                if (model.IsValid && !model.Request(500)) ready = false;
            }
            return ready;
        }

        /// <summary>Vuelve a intentar las piezas que no se pudieron poner con el jugador encima.</summary>
        public static void Retry(List<Prop> props, List<(string Name, Vector3 At, float Heading)> pending)
        {
            var waiting = pending.ToArray();
            pending.Clear();
            foreach (var (name, at, heading) in waiting) Put(props, name, at, heading, pending);
        }

        private static void Put(List<Prop> props, string name, Vector3 point, float heading,
            List<(string Name, Vector3 At, float Heading)> pending)
        {
            // Una carcasa es un coche de escenario: se apunta y no queda pendiente.
            if (ScenicCars.IsShell(name)) { Place(props, name, point, heading); return; }
            int before = props.Count;
            if (point.DistanceTo2D(Game.Player.Character.Position) >= 4.5f) Place(props, name, point, heading);
            // Lo que falte se apunta: un cerco con huecos no sirve.
            if (props.Count == before) pending?.Add((name, point, heading));
        }

        /// <summary>Una pieza suelta, apoyada en el suelo si ya está cargado.</summary>
        public static void Place(List<Prop> props, string name, Vector3 point, float heading)
        {
            var at = Spawn.Ground(point, out var ground) ? ground : point;
            if (ScenicCars.IsShell(name)) { ScenicCars.Offer(at, heading, name); return; }
            var prop = Spawn.Standing(name, at, heading) ?? Spawn.Prop(name, at, heading);
            if (prop != null) props.Add(prop);
        }

        private static bool Measure(string name, out float length, out bool sideways)
        {
            length = 0f;
            sideways = false;
            var model = new Model(name);
            if (!model.IsValid || !model.Request(500)) return false;
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, model.Hash, min, max);
            var size = max.GetResult<Vector3>() - min.GetResult<Vector3>();
            sideways = size.Y > size.X;
            length = Math.Max(0.8f, Math.Max(size.X, size.Y));
            return true;
        }
    }
}
