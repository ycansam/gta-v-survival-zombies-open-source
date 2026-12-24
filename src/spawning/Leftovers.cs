using System.Collections.Generic;
using System.Linq;
using GTA;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Spawning
{
    /// <summary>Custodia cadáveres y vivos sin dueño para que no desaparezcan a la vista.</summary>
    internal static class Leftovers
    {
        private const int StaleMs = 120000, CrowdedMs = 20000;
        private static int SoftCap => Config.CapsSettings.Get("cadaveres_blando");
        private static int HardCap => System.Math.Max(SoftCap, Config.CapsSettings.Get("cadaveres_duro"));

        private sealed class Item
        {
            public Ped Ped;
            public int Since;
            public bool Dead;
        }

        // En orden de llegada: el primero es el más viejo.
        private static readonly List<Item> _items = new List<Item>();

        public static int Count => _items.Count;

        // Soltado al juego pero creado por el mod: al recargar se borra, o la partida traería otro igual.
        private static readonly List<(Entity Entity, int Model)> _disowned = new List<(Entity, int)>();

        public static void Disown(Entity entity)
        {
            if (_disowned.Count > 200) _disowned.RemoveAll(d => !d.Entity.Exists());
            _disowned.Add((entity, entity.Model.Hash));
            entity.MarkAsNoLongerNeeded();
        }

        /// <summary>Milisegundos en custodia, o nulo si no está.</summary>
        public static int? AgeOf(int handle) =>
            _items.FirstOrDefault(i => i.Ped.Handle == handle) is Item item ? Game.GameTime - item.Since : (int?)null;

        public static void Keep(Ped ped, int ageMs = 0)
        {
            if (ped == null || !ped.Exists() || ped.Handle == Game.Player.Character.Handle
                || _items.Any(i => i.Ped.Handle == ped.Handle)) return;
            ped.IsPersistent = true;
            if (ped.IsDead) Unmark(ped);
            _items.Add(new Item { Ped = ped, Since = Game.GameTime - ageMs, Dead = ped.IsDead });
        }

        public static void Update(Ped player)
        {
            UltimoRefugio.Events.Bandits.BanditRemains.Update(player);
            int now = Game.GameTime;
            foreach (var item in _items.ToList())
            {
                var ped = item.Ped;
                if (!ped.Exists())
                {
                    if (item.Dead) StuckLog.Trace($"cadáver retirado fuera de Leftovers id={ped.Handle}");
                    _items.Remove(item);
                    continue;
                }
                item.Dead = ped.IsDead;
                if (item.Dead) Unmark(ped);
                if (ped.IsOnScreen) continue;
                float d = ped.Position.DistanceTo(player.Position);
                if (item.Dead)
                {
                    if (d > 40f && now - item.Since > StaleMs || d > 260f) Release(item, "cadaver-caducado");
                }
                else if (d > 60f)
                {
                    Removals.Log("sobrante-vivo", ped);
                    ped.Delete();
                    _items.Remove(item);
                }
            }

            var dead = _items.Where(i => i.Dead).ToList();
            int extra = dead.Count - SoftCap;
            if (extra <= 0) return;
            foreach (var item in dead.Where(i => now - i.Since > CrowdedMs && !i.Ped.IsOnScreen
                         && i.Ped.Position.DistanceTo(player.Position) > 15f).Take(extra).ToList())
            {
                Release(item, "cadaver-cupo");
                dead.Remove(item);
            }
            foreach (var item in dead.Take(dead.Count - HardCap).ToList()) Release(item, "cadaver-tope");
        }

        public static void Clear()
        {
            UltimoRefugio.Events.Bandits.BanditRemains.Clear();
            foreach (var item in _items.Where(i => i.Ped.Exists())) item.Ped.Delete();
            _items.Clear();
            var player = Game.Player.Character;
            var ride = player.CurrentVehicle;
            foreach (var (entity, model) in _disowned)
                if (entity.Exists() && entity.Model.Hash == model && entity.Handle != player.Handle
                    && (ride == null || entity.Handle != ride.Handle)
                    && !(entity is Vehicle car && Memory.MovedThings.Is(car))) entity.Delete();
            _disowned.Clear();
        }

        // Un cadáver no conserva punto en el radar.
        private static void Unmark(Ped ped)
        {
            var blip = ped.AttachedBlip;
            if (blip == null || !blip.Exists()) return;
            StuckLog.Trace($"minimapa: punto quitado a cadáver id={ped.Handle}");
            blip.Delete();
        }

        private static void Release(Item item, string reason)
        {
            Removals.Log(reason, item.Ped);
            Disown(item.Ped);
            _items.Remove(item);
        }
    }
}
