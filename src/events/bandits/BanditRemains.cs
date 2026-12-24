using System.Collections.Generic;
using System.Linq;
using GTA;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Events.Bandits
{
    /// <summary>
    /// Cadáveres y vehículos de los bandidos caídos: aguantan un rato para poder registrarlos y luego se borran cuando no se ven.
    /// Un coche que el jugador ha conducido ya es suyo y no se toca.
    /// </summary>
    internal static class BanditRemains
    {
        private const int KeepMs = 60000, MaxMs = 180000;
        private const float NearKeep = 15f, Away = 40f, Far = 120f;

        private static readonly Dictionary<int, (Entity Entity, int Model, int Since)> Items = new Dictionary<int, (Entity, int, int)>();

        // Coches de grupos aún vivos: ruedan y chocan sin conductor, y no por eso son del jugador.
        private static readonly Dictionary<int, int> Claimed = new Dictionary<int, int>();

        public static void Claim(Vehicle car)
        {
            if (car != null && car.Exists()) Claimed[car.Handle] = car.Model.Hash;
        }

        public static bool Owns(Entity entity) => entity != null
            && (Items.ContainsKey(entity.Handle) || Claimed.TryGetValue(entity.Handle, out int model) && model == entity.Model.Hash);

        public static int? AgeOf(int handle) => Items.TryGetValue(handle, out var item) ? Game.GameTime - item.Since : (int?)null;

        public static void Add(Entity entity, int ageMs = 0)
        {
            if (entity == null || !entity.Exists() || Items.ContainsKey(entity.Handle)) return;
            entity.IsPersistent = true;
            var blip = entity.AttachedBlip;
            if (blip != null && blip.Exists()) blip.Delete();
            Items[entity.Handle] = (entity, entity.Model.Hash, Game.GameTime - ageMs);
        }

        public static void Update(Ped player)
        {
            foreach (var pair in Items.ToList())
            {
                var (entity, model, since) = pair.Value;
                if (!Alive(entity, model)) { Items.Remove(pair.Key); continue; }
                if (IsPlayers(entity, player)) { Items.Remove(pair.Key); continue; }
                if (entity.IsOnScreen) continue;
                float distance = entity.Position.DistanceTo(player.Position);
                int age = Game.GameTime - since;
                if (distance < NearKeep || distance < Far && (age < KeepMs || distance < Away && age < MaxMs)) continue;
                Breadcrumb.Step("bandidos: retirar resto");
                entity.Delete();
                Items.Remove(pair.Key);
            }
        }

        /// <summary>Al recargar o empezar de nuevo.</summary>
        public static void Clear()
        {
            var player = Game.Player.Character;
            foreach (var (entity, model, _) in Items.Values)
                if (Alive(entity, model) && !IsPlayers(entity, player)) entity.Delete();
            Items.Clear();
            Claimed.Clear();
        }

        // El juego reutiliza los números de las entidades borradas: se comprueba también el modelo.
        private static bool Alive(Entity entity, int model) => entity.Exists() && entity.Model.Hash == model;

        private static bool IsPlayers(Entity entity, Ped player) =>
            entity is Vehicle car && (car == player.CurrentVehicle || car == player.LastVehicle || MovedThings.Is(car));
    }
}
