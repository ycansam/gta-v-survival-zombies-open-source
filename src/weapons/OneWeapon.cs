using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Items;

namespace UltimoRefugio.Weapons
{
    /// <summary>
    /// Aplica <see cref="WeaponSlots"/> al jugador: un arma por ranura. Al conseguir otra de la misma ranura, la anterior
    /// va a la mochila con su munición y accesorios; si no cabe, al suelo. Nunca se pierde.
    /// </summary>
    internal sealed class OneWeapon
    {
        private readonly WorldWeapons _world;
        private readonly Func<ItemStack, bool> _stow;
        private readonly Dictionary<WeaponSlot, uint> _current = new Dictionary<WeaponSlot, uint>();
        private int _next;

        /// <param name="stow">Mete un montón en la mochila; falso si no cabe.</param>
        public OneWeapon(WorldWeapons world, Func<ItemStack, bool> stow)
        {
            _world = world;
            _stow = stow;
        }

        public void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + 400;
            foreach (var slot in WeaponSlots.Limited) Enforce(player, slot);
        }

        private void Enforce(Ped player, WeaponSlot slot)
        {
            var held = Held(player, slot);
            if (held.Count == 0) { _current[slot] = 0; return; }
            if (held.Count == 1) { _current[slot] = held[0]; return; }
            _current.TryGetValue(slot, out uint current);
            uint keep = WeaponSlots.Keep(held, current, Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player));
            foreach (uint weapon in held.Where(g => g != keep)) Displace(player, weapon);
            _current[slot] = keep;
        }

        private static List<uint> Held(Ped player, WeaponSlot slot) => WeaponNames.Known
            .Where(w => WeaponNames.SlotOf(w) == slot && Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, player, w, false)).ToList();

        /// <summary>Verdadero si cogerla no quitaría otra arma de su ranura.</summary>
        public bool IsFree(uint id) => !_current.TryGetValue(WeaponNames.SlotOf(id), out uint current) || current == 0;

        /// <summary>Pone el arma en su ranura; la que la ocupaba pasa a la mochila o al suelo.</summary>
        public void Equip(Ped player, WeaponData data)
        {
            var slot = WeaponNames.SlotOf(data.Id);
            if (slot != WeaponSlot.None)
                foreach (uint other in Held(player, slot).Where(w => w != data.Id)) Displace(player, other);
            // Si ya la lleva, las balas se suman en vez de sustituirse.
            if (slot != WeaponSlot.Melee && Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, player, data.Id, false))
                data.Ammo += Function.Call<int>(Hash.GET_AMMO_IN_PED_WEAPON, player, data.Id);
            data.Give(player, true);
            if (slot != WeaponSlot.None) _current[slot] = data.Id;
        }

        private void Displace(Ped player, uint weapon)
        {
            var data = WeaponData.Capture(player, weapon);
            var def = WeaponCatalog.ByHash(weapon);
            bool stowed = def != null && _stow(data.ToStack(def));
            if (!stowed) _world.Drop(data, player);
            Function.Call(Hash.REMOVE_WEAPON_FROM_PED, player, weapon);
            UltimoRefugio.Ui.Notices.Info($"{WeaponNames.Name(weapon)}: {(stowed ? "a la mochila" : "queda en el suelo")}.");
        }
    }
}
