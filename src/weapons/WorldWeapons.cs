using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Items;
using UltimoRefugio.Saves;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Weapons
{
    /// <summary>
    /// Armas tiradas en el suelo. Los datos viven siempre (y se guardan); el objeto físico solo existe
    /// cerca del jugador, así que nunca hay más que un puñado en pantalla.
    /// </summary>
    internal sealed class WorldWeapons
    {
        private const float ShowRadius = 90f, Reach = 1.8f;
        private const int MaxDrops = 200;

        private sealed class Lying
        {
            public string Id = PersistentId.New('w');
            public WeaponData Data;
            public Vector3 Position;
            public Prop Prop;
            public bool Settled;
            public GroundLife Life = new GroundLife();
        }

        private readonly List<Lying> _drops = new List<Lying>();
        private Lying _near;

        public int Count => _drops.Count;

        public string SaveLine => "drops=" + string.Join(",", _drops.Select(d => PersistentId.Tag(
            d.Data.Serialize() + ":" + GroundSpot.Write(d.Position.X, d.Position.Y, d.Position.Z, d.Life.Left), d.Id)));

        public void Restore(IEnumerable<string> entries)
        {
            foreach (var saved in entries)
            {
                string entry = saved;
                string id = PersistentId.Untag(ref entry, 'w');
                int cut = entry.LastIndexOf(':');
                if (cut < 0) continue;
                var data = WeaponData.Parse(entry.Substring(0, cut));
                if (data == null || _drops.Any(d => d.Id == id) || !GroundSpot.Read(entry.Substring(cut + 1), out float x, out float y, out float z, out double left)) continue;
                _drops.Add(new Lying { Id = id, Data = data, Position = new Vector3(x, y, z), Life = new GroundLife(left) });
            }
        }

        /// <summary>Tira el arma al suelo, delante del jugador y sin superponerla a otra.</summary>
        public void Drop(WeaponData data, Ped player)
        {
            var spot = player.Position + player.ForwardVector * 0.9f + player.RightVector * (_drops.Count % 3 - 1) * 0.35f;
            Spawn.Ground(spot, out var ground);
            if (ground == Vector3.Zero) ground = player.Position - new Vector3(0f, 0f, 0.9f);
            MakeRoom();
            _drops.Add(new Lying { Data = data, Position = ground + new Vector3(0f, 0f, 0.05f) });
        }

        /// <summary>Deja un arma del mundo en un punto: no caduca.</summary>
        public void DropAt(WeaponData data, Vector3 at)
        {
            MakeRoom();
            _drops.Add(new Lying { Data = data, Position = at, Life = GroundLife.Forever() });
        }

        private void MakeRoom()
        {
            if (_drops.Count >= MaxDrops && GroundCap.Victim(_drops, d => true, d => d.Life.Temporary) is Lying old) Forget(old);
        }

        /// <param name="played">Segundos de juego real desde la llamada anterior.</param>
        public void Update(Ped player, double played)
        {
            _near = null;
            float best = Reach;
            foreach (var drop in _drops.ToList())
            {
                if (drop.Life.Elapse(played, drop.Prop != null && drop.Prop.Exists() && drop.Prop.IsOnScreen))
                {
                    Forget(drop);
                    continue;
                }
                float distance = drop.Position.DistanceTo(player.Position);
                if (distance < ShowRadius && (drop.Prop == null || !drop.Prop.Exists())) Create(drop);
                else if (distance >= ShowRadius + 20f && drop.Prop != null) Hide(drop);
                else if (drop.Prop != null) Follow(drop);
                if (distance < best) { best = distance; _near = drop; }
            }
        }

        public string Prompt
        {
            get
            {
                if (_near == null) return null;
                var rarity = RarityInfo.Name(WeaponNames.RarityOf(_near.Data.Id));
                string accessories = _near.Data.Components.Count > 0 ? $", {_near.Data.Components.Count} accesorios" : "";
                return $"Pulsa ~INPUT_CONTEXT~ para coger {WeaponNames.Name(_near.Data.Id)} [{rarity}] ({_near.Data.Ammo} balas{accessories})";
            }
        }

        /// <summary>Coge el arma de delante: la que llevaba el jugador se queda en el suelo.</summary>
        public bool PickUp(Ped player, OneWeapon rule)
        {
            if (_near == null) return false;
            var drop = _near;
            Forget(drop);
            rule.Equip(player, drop.Data);
            return true;
        }

        public void Clear()
        {
            foreach (var drop in _drops) Hide(drop);
        }

        private void Forget(Lying drop)
        {
            Hide(drop);
            _drops.Remove(drop);
            if (_near == drop) _near = null;
        }

        private static void Create(Lying drop)
        {
            int handle = Function.Call<int>(Hash.CREATE_WEAPON_OBJECT, drop.Data.Id, 0,
                drop.Position.X, drop.Position.Y, drop.Position.Z, true, 1f, 0, 0, 0);
            if (handle == 0) return;
            foreach (uint component in drop.Data.Components)
                Function.Call(Hash.GIVE_WEAPON_COMPONENT_TO_WEAPON_OBJECT, handle, component);
            var prop = Entity.FromHandle(handle) as Prop;
            if (prop == null) return;
            Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, handle);
            // Congelada solo hasta que cargue el suelo; luego es dinámica (ver Follow).
            prop.IsPositionFrozen = true;
            drop.Settled = false;
            drop.Prop = prop;
        }

        /// <summary>Con el suelo cargado el arma se suelta con física; si se empuja o arrastra, el dato la sigue.</summary>
        private static void Follow(Lying drop)
        {
            var prop = drop.Prop;
            if (!prop.Exists()) return;
            if (!drop.Settled)
            {
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, drop.Position.X, drop.Position.Y, drop.Position.Z);
                if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, prop)) return;
                Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, prop);
                Function.Call(Hash.SET_ENTITY_COLLISION, prop, true, true);
                Function.Call(Hash.SET_ENTITY_DYNAMIC, prop, true);
                prop.IsPositionFrozen = false;
                Function.Call(Hash.ACTIVATE_PHYSICS, prop);
                drop.Settled = true;
                drop.Position = prop.Position;
                return;
            }
            if (prop.Position.DistanceTo(drop.Position) > 0.05f) drop.Position = prop.Position;
        }

        private static void Hide(Lying drop)
        {
            if (drop.Prop != null && drop.Prop.Exists()) drop.Prop.Delete();
            drop.Prop = null;
        }
    }
}
