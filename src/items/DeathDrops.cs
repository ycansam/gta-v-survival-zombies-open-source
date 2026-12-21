using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Bag;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;
using UltimoRefugio.Weapons;

namespace UltimoRefugio.Items
{
    /// <summary>
    /// Qué llevan los muertos. Solo observa cadáveres cercanos: no toca el comportamiento de nadie. El contenido se
    /// guarda en el cadáver (no cae al suelo) y se coge al registrarlo (<c>CorpseMenu</c>).
    /// Infectados y civiles dejan objetos corrientes y a veces ropa, y nunca dinero; los soldados,
    /// armas (descargadas casi siempre), munición, accesorios y chalecos.
    /// </summary>
    internal sealed class DeathDrops
    {
        private const float Radius = 45f;
        private const int EveryMs = 700;

        private static readonly uint[] SoldierGuns =
        {
            (uint)WeaponHash.CarbineRifle, (uint)WeaponHash.SMG, (uint)WeaponHash.PumpShotgun,
            (uint)WeaponHash.AssaultRifle, (uint)WeaponHash.CombatPistol, (uint)WeaponHash.MarksmanRifle,
        };

        private readonly LootRoller _roller = new LootRoller(() => Spawn.Range(0f, 1f));
        private readonly HashSet<int> _done = new HashSet<int>();
        private readonly Dictionary<int, List<LootEntry>> _loot = new Dictionary<int, List<LootEntry>>();
        private int _next;

        /// <summary>Saca lo que lleva el cadáver (vacío si nada); lo no cogido se devuelve con <see cref="Store"/>.</summary>
        public List<LootEntry> Take(int handle)
        {
            if (!_loot.TryGetValue(handle, out var list)) return new List<LootEntry>();
            _loot.Remove(handle);
            return list;
        }

        public void Store(int handle, IEnumerable<LootEntry> rest)
        {
            var list = rest.ToList();
            if (list.Count > 0) _loot[handle] = list;
        }

        public void Update(Ped player)
        {
            // Sin dinero en ningún cadáver.
            Function.Call(Hash.SET_AMBIENT_PEDS_DROP_MONEY, false);
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EveryMs;
            if (_done.Count > 400) Prune();
            foreach (var body in World.GetNearbyPeds(player, Radius))
            {
                if (body == player || !body.IsHuman || !body.IsDead || !_done.Add(body.Handle)) continue;
                Function.Call(Hash.SET_PED_MONEY, body, 0);
                var carried = Outposts.IsSoldier(body) ? SoldierLoot() : CommonLoot(player);
                if (carried.Count > 0) _loot[body.Handle] = carried;
            }
        }

        // Olvida los cadáveres que ya no existen; si siguen siendo demasiados, todo.
        private void Prune()
        {
            _done.RemoveWhere(h => !Alive(h));
            foreach (var h in _loot.Keys.Where(h => !Alive(h)).ToList()) _loot.Remove(h);
            if (_done.Count <= 400) return;
            _done.Clear();
            _loot.Clear();
        }

        private static bool Alive(int handle)
        {
            var entity = Entity.FromHandle(handle);
            return entity != null && entity.Exists();
        }

        private List<LootEntry> CommonLoot(Ped player)
        {
            var list = new List<LootEntry>();
            if (Spawn.Next(0, 100) >= 40) return list;
            var stack = _roller.Roll(LootPlace.Infected, 0.1f);
            if (stack == null) return list;
            if (stack.Def.Category == ItemCategory.Clothing)
            {
                var garment = Garment.Random(player);
                if (garment == null) return list;
                stack = new ItemStack(ItemCatalog.Get("garment")) { Attachments = garment.Serialize().Replace(':', '_') };
            }
            list.Add(LootEntry.Of(stack));
            return list;
        }

        private List<LootEntry> SoldierLoot()
        {
            var list = new List<LootEntry>();
            if (Spawn.Next(0, 100) < 45)
            {
                // Casi nunca llevan el cargador puesto.
                int ammo = Spawn.Next(0, 100) < 85 ? 0 : Spawn.Next(4, 13);
                list.Add(LootEntry.Gun((WeaponHash)SoldierGuns[Spawn.Next(0, SoldierGuns.Length)], ammo));
            }
            int rolls = Spawn.Next(1, 4);
            for (int i = 0; i < rolls; i++)
            {
                var stack = _roller.Roll(LootPlace.Soldier, 0.8f);
                if (stack != null && stack.Def.Category != ItemCategory.Clothing) list.Add(LootEntry.Of(stack));
            }
            return list;
        }
    }
}
