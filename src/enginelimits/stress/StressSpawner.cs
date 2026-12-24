using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace UltimoRefugio.EngineLimits.Stress
{
    /// <summary>Crea las entidades de la prueba y borra solo esas.</summary>
    internal sealed class StressSpawner
    {
        private static readonly string[] Models = { "a_m_y_hipster_01", "prop_barrel_02a", "blista" };
        private readonly List<Entity> _created = new List<Entity>();
        private Vector3 _origin;

        public int Count => _created.Count;

        public void Origin(Vector3 at) => _origin = at;

        /// <summary>Falso mientras el modelo no está cargado. No se libera después: soltarlo ha cerrado el juego.</summary>
        public static bool Ready(StressKind kind)
        {
            var model = new Model(Models[(int)kind]);
            if (model.IsLoaded) return true;
            model.Request();
            return false;
        }

        public bool Create(StressKind kind)
        {
            var model = new Model(Models[(int)kind]);
            var (x, y) = StressPlan.Offset(_created.Count, kind == StressKind.Vehicles ? 7f : 1.6f, kind == StressKind.Vehicles ? 1 : 4);
            var at = _origin + new Vector3(x, y, 0f);
            Entity entity;
            if (kind == StressKind.Peds) entity = World.CreatePed(model, at);
            else if (kind == StressKind.Props) entity = World.CreatePropNoOffset(model, at, false);
            else entity = World.CreateVehicle(model, at);
            if (entity == null) return false;
            entity.IsPersistent = true;
            entity.IsPositionFrozen = true;
            if (entity is Ped ped) ped.BlockPermanentEvents = true;
            _created.Add(entity);
            return true;
        }

        /// <summary>Borra hasta <paramref name="amount"/>; verdadero cuando no queda nada.</summary>
        public bool Delete(int amount)
        {
            foreach (var entity in _created.Skip(System.Math.Max(0, _created.Count - amount)).ToList())
            {
                if (entity.Exists()) entity.Delete();
                _created.RemoveAt(_created.Count - 1);
            }
            return _created.Count == 0;
        }
    }
}
