using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Scenario
{
    /// <summary>Registro de los carriles libres que hay abiertos en los cortes.</summary>
    internal sealed class Corridors
    {
        private readonly Dictionary<string, Corridor> _all = new Dictionary<string, Corridor>();

        public IEnumerable<Corridor> All => _all.Values;

        public void Add(Corridor corridor) => _all[corridor.Id] = corridor;

        public bool Blocks(int model, Vector3 at, Vector3 rotation) =>
            _all.Values.Any(c => c.Hits(model, at, rotation));

        /// <summary>Borra lo recién puesto que invada un carril.</summary>
        public void Cut(List<Prop> props)
        {
            // Desactivado: ningún objeto se borra por estar en la ruta de un camión.
            if (true) return;
            foreach (var prop in props.Where(p => p.Exists() && Blocks(p.Model.Hash, p.Position, p.Rotation)).ToList())
            {
                prop.Delete();
                props.Remove(prop);
            }
        }

        /// <summary>El carril que empieza delante y en qué sentido se recorre; nulo si no hay.</summary>
        public (Corridor Corridor, int Sign)? Ahead(Vector3 front, Vector3 forward, float reach = 35f)
        {
            foreach (var corridor in _all.Values)
                foreach (int sign in new[] { 1, -1 })
                {
                    var entry = sign > 0 ? corridor.Line[0] : corridor.Line[corridor.Line.Count - 1];
                    var next = sign > 0 ? corridor.Line[1] : corridor.Line[corridor.Line.Count - 2];
                    var way = entry - front;
                    if (way.Length() > reach) continue;
                    var into = next - entry;
                    into.Normalize();
                    if (Vector3.Dot(forward, into) < 0.5f) continue;
                    // La boca delante (o recién pisada) y sin desviarse de la calzada.
                    float along = way.X * forward.X + way.Y * forward.Y;
                    float side = Math.Abs(way.X * forward.Y - way.Y * forward.X);
                    if (along > -6f && side < 8f) return (corridor, sign);
                }
            return null;
        }
    }
}
