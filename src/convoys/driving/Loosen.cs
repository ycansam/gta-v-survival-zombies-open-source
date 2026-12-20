using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Lo que estorba al camión atascado no desaparece ni se atraviesa: lo fijo se vuelve dinámico y todo pesa poco durante un rato,
    /// para que el camión pueda empujarlo o arrastrarlo. Cuando el jugador se aleja, cada objeto vuelve a su sitio y a su estado.
    /// </summary>
    internal static class Loosen
    {
        private sealed class Saved
        {
            public Entity Entity;
            public Vector3 Position, Rotation;
            public bool WasFrozen;
        }

        private const float RamReach = 30f, Reach = 16f, Away = 160f, LightKg = 20f;
        private static readonly Dictionary<int, Saved> Held = new Dictionary<int, Saved>();
        private static int _checkAt;

        public static int Count => Held.Count;

        /// <summary>Suelta lo que hay delante del camión (fijo → dinámico, ligero).</summary>
        public static void Ahead(Vehicle truck, Vehicle trailer)
        {
            var forward = truck.ForwardVector;
            forward.Z = 0f;
            forward.Normalize();
            var centre = truck.Position + forward * (Reach / 2f);
            foreach (var entity in World.GetNearbyProps(centre, Reach).Cast<Entity>().Concat(World.GetNearbyVehicles(centre, Reach)))
            {
                if (entity == null || !entity.Exists() || entity.Handle == truck.Handle || trailer != null && entity.Handle == trailer.Handle) continue;
                if (entity is Vehicle other && (other.Driver != null && other.Driver.Exists() || ConvoyBody.IsArmored(other))) continue;
                Take(entity);
            }
        }

        /// <summary>
        /// Con el camión en marcha: lo empujable que hay delante (y que el juego tiene anclado) se suelta antes de llegar, para que lo embista
        /// sin frenar. Lo fijo de verdad (mapa, muros) no se toca.
        /// </summary>
        public static void Rams(Vehicle truck, Vehicle trailer)
        {
            var forward = truck.ForwardVector;
            forward.Z = 0f;
            forward.Normalize();
            var centre = truck.Position + forward * (RamReach / 2f);
            foreach (var entity in World.GetNearbyProps(centre, RamReach).Cast<Entity>().Concat(World.GetNearbyVehicles(centre, RamReach)))
            {
                if (entity == null || !entity.Exists() || entity.Handle == truck.Handle || trailer != null && entity.Handle == trailer.Handle) continue;
                if (entity is Vehicle other && (other.Driver != null && other.Driver.Exists() || ConvoyBody.IsArmored(other))) continue;
                if (!entity.IsPositionFrozen || Held.ContainsKey(entity.Handle) || Classifier.Of(entity) != Mobility.Pushable) continue;
                Take(entity);
            }
        }

        private static void Take(Entity entity)
        {
            if (Held.ContainsKey(entity.Handle)) return;
            Held[entity.Handle] = new Saved { Entity = entity, Position = entity.Position, Rotation = entity.Rotation, WasFrozen = entity.IsPositionFrozen };
            entity.IsPositionFrozen = false;
            if (entity is Prop)
            {
                Function.Call(Hash.SET_ENTITY_DYNAMIC, entity, true);
                Function.Call(Hash.SET_OBJECT_PHYSICS_PARAMS, entity, LightKg, 1f, 1f, 0f, 0f, 0.02f, 0.02f, 0f, 0f, 0f, 0f, 0f, 0f);
            }
            Function.Call(Hash.ACTIVATE_PHYSICS, entity);
        }

        /// <summary>Se llama cada poco: lo soltado vuelve a su sitio cuando el jugador está lejos y no lo ve.</summary>
        public static void Update(Vector3 player)
        {
            int now = Game.GameTime;
            if (now < _checkAt || Held.Count == 0) return;
            _checkAt = now + 1500;
            foreach (var key in Held.Keys.ToList())
            {
                var saved = Held[key];
                if (!saved.Entity.Exists()) { Held.Remove(key); continue; }
                if (saved.Entity.Position.DistanceTo(player) < Away || saved.Entity.IsOnScreen) continue;
                Put(saved);
                Held.Remove(key);
            }
        }

        /// <summary>Al recargar o descartar: todo vuelve ya a su sitio.</summary>
        public static void RestoreAll()
        {
            foreach (var saved in Held.Values) if (saved.Entity.Exists()) Put(saved);
            Held.Clear();
        }

        private static void Put(Saved saved)
        {
            var e = saved.Entity;
            e.Velocity = Vector3.Zero;
            e.PositionNoOffset = saved.Position;
            e.Rotation = saved.Rotation;
            if (saved.WasFrozen) e.IsPositionFrozen = true;
        }
    }
}
