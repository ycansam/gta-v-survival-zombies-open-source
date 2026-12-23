using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Weapons
{
    /// <summary>Un arma con su munición y accesorios, para llevarla, soltarla y guardarla.</summary>
    internal sealed class WeaponData
    {
        private static readonly uint[] AllComponents =
            Enum.GetValues(typeof(WeaponComponentHash)).Cast<WeaponComponentHash>().Select(c => (uint)c).Distinct().ToArray();

        public uint Id { get; set; }
        public int Ammo { get; set; }
        public List<uint> Components { get; } = new List<uint>();
        public int Condition { get; set; } = 100;

        public static WeaponData Capture(Ped ped, uint hash)
        {
            UltimoRefugio.Diagnostics.Breadcrumb.Step("guardar arma " + hash + ": municion");
            var data = new WeaponData { Id = hash, Ammo = Function.Call<int>(Hash.GET_AMMO_IN_PED_WEAPON, ped, hash), Condition = WeaponWear.Get(hash) };
            foreach (uint component in AllComponents)
            {
                // Solo se pregunta por los accesorios que ese arma admite: preguntar por los demás es lo que el juego no aguanta.
                UltimoRefugio.Diagnostics.Breadcrumb.Step("guardar arma " + hash + ": accesorio " + component);
                if (!Function.Call<bool>(Hash.DOES_WEAPON_TAKE_WEAPON_COMPONENT, hash, component)) continue;
                if (Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON_COMPONENT, ped, hash, component)) data.Components.Add(component);
            }
            return data;
        }

        /// <summary>La da al ped con su munición exacta y sus accesorios.</summary>
        public void Give(Ped ped, bool inHand)
        {
            Function.Call(Hash.GIVE_WEAPON_TO_PED, ped, Id, Ammo, inHand, inHand);
            Function.Call(Hash.SET_PED_AMMO, ped, Id, Ammo);
            if (ped == Game.Player.Character) WeaponWear.Set(Id, Condition);
            foreach (uint component in Components)
                Function.Call(Hash.GIVE_WEAPON_COMPONENT_TO_PED, ped, Id, component);
        }

        /// <summary>Como objeto de la mochila.</summary>
        public UltimoRefugio.Items.ItemStack ToStack(UltimoRefugio.Items.ItemDef def) =>
            new UltimoRefugio.Items.ItemStack(def) { Charge = Math.Max(0, Ammo), Attachments = string.Join("+", Components), Condition = Condition };

        public static WeaponData FromStack(UltimoRefugio.Items.ItemStack stack)
        {
            uint id = stack.Def.Weapon;
            var data = new WeaponData { Id = id, Ammo = WeaponNames.SlotOf(id) == WeaponSlot.Melee ? 1 : stack.Charge, Condition = stack.Condition };
            foreach (var c in (stack.Attachments ?? "").Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries))
                if (uint.TryParse(c, out uint component)) data.Components.Add(component);
            return data;
        }

        public string Serialize() => $"{Id}:{Ammo}:{string.Join("+", Components)}" + (Condition < 100 ? ":" + Condition : "");

        public static WeaponData Parse(string text)
        {
            var p = text.Split(':');
            if (p.Length < 2 || !uint.TryParse(p[0], out uint hash) || !int.TryParse(p[1], out int ammo)) return null;
            var data = new WeaponData { Id = hash, Ammo = ammo };
            if (p.Length > 2)
                foreach (var c in p[2].Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries))
                    if (uint.TryParse(c, out uint component)) data.Components.Add(component);
            if (p.Length > 3 && int.TryParse(p[3], out int condition)) data.Condition = Math.Max(1, Math.Min(100, condition));
            return data;
        }
    }
}
