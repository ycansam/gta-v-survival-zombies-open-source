using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Scenario
{
    /// <summary>Recinto cerrado de planta irregular con una sola entrada.</summary>
    internal sealed class Enclosure
    {
        private const float GateWidth = 7f, SealedGateWidth = 9f;
        private const string Block = "prop_container_05a";
        private readonly string[] _fill;
        // Contorno en fracciones del radio; el lado 3 lleva la entrada.
        private static readonly (float X, float Y)[] Shape =
        {
            (-1f, -0.7f), (-0.6f, -1f), (0.65f, -0.92f), (1f, -0.6f),
            (1f, 0.68f), (0.62f, 1f), (-0.68f, 0.93f), (-1f, 0.6f),
        };
        private static readonly int[] TowerCorners = { 1, 2, 5, 6 };

        private readonly Vector3[] _corners;

        /// <param name="facing">Rumbo en radianes hacia el que mira una de las entradas.</param>
        /// <param name="isSealed">Contenedores sin huecos ni nada que se pueda saltar.</param>
        public Enclosure(Vector3 center, float radius, double facing = 0, bool isSealed = false, string[] fill = null)
        {
            _fill = fill ?? new[] { "prop_mb_hesco_06" };
            Center = center;
            Radius = radius;
            Sealed = isSealed;
            Facing = facing;
            float cos = (float)Math.Cos(facing), sin = (float)Math.Sin(facing);
            _corners = Shape.Select(p => center + new Vector3(p.X * cos - p.Y * sin, p.X * sin + p.Y * cos, 0f) * radius).ToArray();
        }

        public Vector3 Center { get; }
        public float Radius { get; }
        /// <summary>Rumbo en radianes de la entrada.</summary>
        public double Facing { get; }
        /// <summary>Todos sus modelos cargados.</summary>
        public bool Ready => !Sealed || WallBuilder.Ready(
            _fill.Concat(WallStyle.Debris).Concat(WallStyle.Cars).Concat(Config.CampMaterials.GateBuses));

        // Los campamentos son los de chatarra mezclada; lo militar usa un solo material.
        private bool IsCamp => Sealed && _fill.Length > 1;

        private string Bus => Config.CampMaterials.GateBuses[0];

        private float GateSize
        {
            get
            {
                if (!IsCamp) return Sealed ? SealedGateWidth : GateWidth;
                float bus = WallBuilder.Width(Bus);
                // Justo lo que ocupa el autobús, o dos autobuses con un carril en medio.
                return Config.CampMaterials.ThroughBus ? bus + 0.2f : 2f * bus + 3.4f;
            }
        }
        public bool Sealed { get; }

        /// <summary>Extremos de cada portón.</summary>
        public IEnumerable<(Vector3 From, Vector3 To)> Gates => new[] { 3 }.Select(i =>
        {
            var from = _corners[i];
            var to = _corners[(i + 1) % _corners.Length];
            var direction = to - from;
            direction.Normalize();
            var middle = (from + to) * 0.5f;
            float half = GateSize / 2f;
            return (middle - direction * half, middle + direction * half);
        });

        /// <summary>Dos puestos a cada lado de cada entrada, por dentro y mirando hacia fuera.</summary>
        public IEnumerable<(Vector3 At, float Heading)> GatePosts()
        {
            foreach (var (from, to) in Gates)
            {
                var outward = (from + to) * 0.5f - Center;
                outward.Normalize();
                float heading = (float)(Math.Atan2(outward.Y, outward.X) * 180.0 / Math.PI) - 90f;
                var aside = to - from;
                aside.Normalize();
                // En los campamentos, a los lados del autobús y no contra él.
                float clear = IsCamp ? 1.8f : 0f;
                foreach (var end in new[] { from - aside * clear, to + aside * clear })
                {
                    yield return (end - outward * 3f, heading);
                    yield return (end - outward * 6f, heading);
                }
            }
        }

        public bool Contains(Vector3 point)
        {
            bool inside = false;
            for (int i = 0, j = _corners.Length - 1; i < _corners.Length; j = i++)
            {
                var a = _corners[i];
                var b = _corners[j];
                if (a.Y > point.Y != b.Y > point.Y && point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X)
                    inside = !inside;
            }
            return inside;
        }

        public float DistanceToWall(Vector3 point) => Enumerable.Range(0, _corners.Length).Min(i =>
        {
            var a = _corners[i];
            var edge = _corners[(i + 1) % _corners.Length] - a;
            float t = ((point.X - a.X) * edge.X + (point.Y - a.Y) * edge.Y) / (edge.X * edge.X + edge.Y * edge.Y);
            return point.DistanceTo2D(a + edge * Math.Max(0f, Math.Min(1f, t)));
        });

        /// <param name="taken">Terreno de otro recinto: ahí no se amontona nada por fuera.</param>
        public List<Prop> Build(string[][] styles, int seed, List<(string, Vector3, float)> pending = null,
            Func<Vector3, bool> taken = null)
        {
            var props = new List<Prop>();
            var gates = Gates.ToArray();
            for (int i = 0; i < _corners.Length; i++)
            {
                var from = _corners[i];
                var to = _corners[(i + 1) % _corners.Length];
                if (i == 3)
                {
                    var (left, right) = gates[0];
                    Wall(props, from, left, styles, seed + i, pending);
                    Wall(props, right, to, styles, seed + i + 1, pending);
                    Gatehouse(props, left, right, pending);
                }
                else Wall(props, from, to, styles, seed + i, pending);
                if (Sealed && i != 3) Outer(props, from, to, seed + i, pending, taken);
            }
            return props;
        }

        /// <summary>Contenedores por dentro de las esquinas para los tiradores.</summary>
        public IEnumerable<(Vector3 From, Vector3 To)> Sides =>
            _corners.Select((c, i) => (c, _corners[(i + 1) % _corners.Length]));

        /// <summary>Dónde van los contenedores de los tiradores, por dentro de las esquinas.</summary>
        public IEnumerable<Vector3> TowerSpots() => TowerCorners.Select(i =>
        {
            var inward = Center - _corners[i];
            inward.Normalize();
            return _corners[i] + inward * 3.5f;
        });

        public List<Prop> Towers()
        {
            var towers = new List<Prop>();
            foreach (var at in TowerSpots())
            {
                var inward = Center - at;
                float heading = (float)(Math.Atan2(inward.Y, inward.X) * 180.0 / Math.PI) + 90f;
                WallBuilder.Place(towers, Block, at, heading);
            }
            return towers;
        }

        // Segunda fila por fuera: coches en lo militar, trastos en los campamentos.
        private void Outer(List<Prop> props, Vector3 from, Vector3 to, int seed,
            List<(string, Vector3, float)> pending, Func<Vector3, bool> taken)
        {
            var outward = (from + to) * 0.5f - Center;
            outward.Normalize();
            WallBuilder.SealMixed(props, from + outward * 2.4f, to + outward * 2.4f,
                _fill.Length > 1 ? WallStyle.Debris : WallStyle.Cars, seed, pending, 0.95f, taken);
        }

        private void Wall(List<Prop> props, Vector3 from, Vector3 to, string[][] styles, int seed,
            List<(string, Vector3, float)> pending)
        {
            if (!Sealed) WallBuilder.Line(props, from, to, styles[seed % styles.Length], seed);
            else if (_fill.Length == 1) WallBuilder.Seal(props, from, to, _fill[0], pending);
            else WallBuilder.SealMixed(props, from, to, _fill, seed, pending, 0.8f);
        }

        // Sacos y focos a los lados del paso; en los campamentos, el autobús que lo cruza, siempre ahí.
        private void Gatehouse(List<Prop> props, Vector3 left, Vector3 right,
            List<(string, Vector3, float)> pending)
        {
            var direction = right - left;
            direction.Normalize();
            var middle = (left + right) * 0.5f;
            var outward = middle - Center;
            outward.Normalize();
            float heading = (float)(Math.Atan2(direction.Y, direction.X) * 180.0 / Math.PI);
            if (IsCamp)
            {
                float side = GateSize / 2f + 1.2f;
                foreach (float way in new[] { -1f, 1f })
                    WallBuilder.Place(props, "prop_worklight_03b", middle + direction * (way * side) - outward * 2f, heading);
                // De través en el muro: una puerta queda fuera y la otra dentro.
                if (Config.CampMaterials.ThroughBus) WallBuilder.Lengthwise(props, Bus, middle, outward, pending);
                else
                {
                    float apart = WallBuilder.Width(Bus) / 2f + 1.7f;
                    foreach (float way in new[] { -1f, 1f })
                        WallBuilder.Lengthwise(props, Bus, middle + direction * (way * apart), outward, pending);
                }
                return;
            }
            foreach (var post in new[] { left, right })
            {
                WallBuilder.Place(props, "prop_mb_sandblock_01", post - outward * 2.5f, heading);
                WallBuilder.Place(props, "prop_worklight_03b", post - outward * 3.5f, heading);
            }
        }
    }
}
