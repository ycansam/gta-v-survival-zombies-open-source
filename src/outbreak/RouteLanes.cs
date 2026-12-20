using System.Collections.Generic;
using System.Linq;
using GTA;

namespace UltimoRefugio.Scenario
{
    /// <summary>
    /// Las rutas de los transportes tomadas como carriles libres: ningún resto de ruinas se queda encima de ellas.
    /// Distinto de <see cref="Corridors"/>: aquí el camión no se guía, solo se despeja el camino.
    /// </summary>
    internal sealed class RouteLanes
    {
        private readonly Dictionary<string, Corridor> _lanes = new Dictionary<string, Corridor>();

        public IEnumerable<Corridor> All => _lanes.Values;

        /// <summary>Cada transporte tiene un solo carril: el de su ruta actual.</summary>
        public void Replace(string owner, Corridor lane) => _lanes[owner] = lane;

        public bool Hits(Entity entity) =>
            entity.Exists() && _lanes.Values.Any(l => l.Hits(entity.Model.Hash, entity.Position, entity.Rotation));

        /// <summary>Retira de la lista, y del mundo, lo que cae sobre una ruta.</summary>
        public void Cut(ICollection<Entity> entities)
        {
            // Desactivado: ningún objeto se borra por estar en la ruta de un camión.
            if (true) return;
            foreach (var entity in entities.Where(e => (e is Vehicle || e is Prop) && Hits(e)).ToList())
            {
                entity.Delete();
                entities.Remove(entity);
            }
        }
    }
}
