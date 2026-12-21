using System;
using System.Linq;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Weapons
{
    /// <summary>
    /// Dos casillas de arma: una de fuego y una cuerpo a cuerpo. Al conseguir otra de la misma casilla, la anterior se tira
    /// al suelo con su munición y sus accesorios. Las arrojadizas, la linterna y los puños quedan fuera.
    /// </summary>
    internal sealed class OneWeapon
    {
        private sealed class Slot
        {
            public Func<uint, bool> Kind;
            public uint Current;
        }

        private static readonly uint[] AllWeapons = Enum.GetValues(typeof(WeaponHash)).Cast<WeaponHash>()
            .Select(w => (uint)w).Distinct().ToArray();

        private readonly WorldWeapons _world;
        private readonly Slot _gun = new Slot { Kind = WeaponNames.IsPrimary };
        private readonly Slot _melee = new Slot { Kind = WeaponNames.IsMelee };
        private int _next;

        public OneWeapon(WorldWeapons world) => _world = world;

        public void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + 400;
            Enforce(player, _gun);
            Enforce(player, _melee);
        }

        private void Enforce(Ped player, Slot slot)
        {
            var held = AllWeapons.Where(w => slot.Kind(w) && Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, player, w, false)).ToList();
            if (held.Count == 0) { slot.Current = 0; return; }
            if (held.Count == 1) { slot.Current = held[0]; return; }
            // La nueva es la que no era la de la casilla; si hay varias, la que tiene en la mano.
            var fresh = held.Where(g => g != slot.Current).ToList();
            uint selected = Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player);
            uint keep = fresh.Contains(selected) ? selected : fresh.Count > 0 ? fresh[0] : selected;
            if (!held.Contains(keep)) keep = held[0];
            foreach (uint weapon in held.Where(g => g != keep)) Discard(player, weapon);
            slot.Current = keep;
        }

        /// <summary>El arma del suelo ocupa su casilla; la que se llevaba en ella se queda en su lugar.</summary>
        public void Equip(Ped player, WeaponData data)
        {
            var slot = _gun.Kind(data.Id) ? _gun : _melee.Kind(data.Id) ? _melee : null;
            if (slot != null && slot.Current != 0 && Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, player, slot.Current, false))
                Discard(player, slot.Current);
            data.Give(player, true);
            if (slot != null) slot.Current = data.Id;
        }

        private void Discard(Ped player, uint weapon)
        {
            _world.Drop(WeaponData.Capture(player, weapon), player);
            Function.Call(Hash.REMOVE_WEAPON_FROM_PED, player, weapon);
        }
    }
}
