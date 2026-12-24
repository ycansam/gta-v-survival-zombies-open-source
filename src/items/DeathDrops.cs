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
        private readonly CorpseStash<LootEntry> _loot = new CorpseStash<LootEntry>();
        private int _next;

        /// <summary>Saca lo que lleva el cadáver (vacío si nada); lo no cogido se devuelve con <see cref="Store"/>.</summary>
        public List<LootEntry> Take(Ped body)
        {
            // Se rellena antes de sacar: si no, una pasada posterior pisaría lo devuelto al cuerpo.
            Fill(body);
            return _loot.Take(body.Handle);
        }

        public void Store(int handle, IEnumerable<LootEntry> rest) => _loot.Store(handle, rest);

        /// <summary>Lo que lleva el cadáver sin sacárselo, para guardarlo.</summary>
        public IReadOnlyList<LootEntry> Peek(Ped body)
        {
            Fill(body);
            return _loot.Peek(body.Handle);
        }

        /// <summary>Cadáver recargado: lleva lo guardado y no se sortea nada más.</summary>
        public void Restore(Ped body, IEnumerable<LootEntry> entries)
        {
            _done.Add(body.Handle);
            _loot.Forget(body.Handle);
            _loot.Store(body.Handle, entries);
        }

        /// <summary>Al descartar la partida: un cuerpo ya repartido que siguiera ahí daría botín otra vez.</summary>
        public void ClearBodies()
        {
            var player = Game.Player.Character;
            foreach (int handle in _done)
                if (Entity.FromHandle(handle) is Ped body && body.Exists() && body.IsDead && body.Handle != player.Handle) body.Delete();
            _done.Clear();
            _loot.Clear();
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
                if (body != player && body.IsHuman && body.IsDead) Fill(body);
            }
        }

        // Cada cadáver se rellena una sola vez.
        private void Fill(Ped body)
        {
            if (!_done.Add(body.Handle)) return;
            Function.Call(Hash.SET_PED_MONEY, body, 0);
            _loot.Store(body.Handle, Outposts.IsSoldier(body) ? SoldierLoot() : CommonLoot(RoleOf(body)));
        }

        // Olvida los cadáveres que ya no existen; si siguen siendo demasiados, todo.
        private void Prune()
        {
            _done.RemoveWhere(h => !Alive(h));
            foreach (var h in _loot.Handles.Where(h => !Alive(h))) _loot.Forget(h);
            if (_done.Count <= 400) return;
            _done.Clear();
            _loot.Clear();
        }

        private static bool Alive(int handle)
        {
            var entity = Entity.FromHandle(handle);
            return entity != null && entity.Exists();
        }

        private static CorpseRole RoleOf(Ped body)
        {
            int hash = body.Model.Hash;
            foreach (var model in CorpseRole.Models)
                if (Game.GenerateHash(model) == hash) return CorpseRole.Of(model);
            return CorpseRole.Of(null);
        }

        private List<LootEntry> CommonLoot(CorpseRole role)
        {
            var list = new List<LootEntry>();
            if (Spawn.Next(0, 100) < role.Carry * Config.LootTuning.Get("cadaveres") && _roller.Roll(role.Place, role.Factor, 0.1f) is ItemStack stack && CorpseRole.Carries(stack.Def))
                list.Add(LootEntry.Of(stack));
            if (Spawn.Next(0, 100) < role.Personal)
                list.Add(LootEntry.Of(new ItemStack(ItemCatalog.Get(CorpseRole.PersonalItems[Spawn.Next(0, CorpseRole.PersonalItems.Length)]))));
            if (role.Uniform != null && Spawn.Next(0, 100) < 8) list.Add(LootEntry.Of(new ItemStack(ItemCatalog.Get(role.Uniform))));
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
                if (stack != null) list.Add(LootEntry.Of(stack));
            }
            return list;
        }
    }
}
