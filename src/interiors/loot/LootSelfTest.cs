using System;
using System.Linq;
using GTA;
using UltimoRefugio.Config;
using UltimoRefugio.Items;

namespace UltimoRefugio.Interiors.Loot
{
    /// <summary>Prueba de humo del botín (interruptor `prueba_botin`): 1000 tiradas por tipo de interior, resumen en la traza.</summary>
    internal static class LootSelfTest
    {
        public const string Switch = "prueba_botin";
        private const int Rolls = 1000;

        public static void Run()
        {
            if (!Diagnostics.Switches.Opt(Switch)) return;
            var types = InteriorLootSettings.Types.Select(t => (Name: t, Rule: InteriorLootSettings.For(t)))
                .Concat(new[] { (Name: "(abandonado)", Rule: InteriorLootSettings.Abandoned) });
            foreach (var type in types)
            {
                var roller = new LootRoller(new Random(1234).NextDouble);
                var allowed = LootProfile.For(type.Rule.Place).Select(p => p.Group).ToList();
                int nulls = 0, foreign = 0, weapons = 0;
                for (int i = 0; i < Rolls; i++)
                {
                    ItemStack stack = roller.Roll(type.Rule.Place, type.Rule.Quality);
                    if (stack == null) nulls++;
                    else if (!allowed.Contains(stack.Def.Group)) foreign++;
                    else if (stack.Def.IsWeapon) weapons++;
                }
                bool ok = nulls <= Rolls * 0.05 && foreign == 0;
                Diagnostics.StuckLog.Trace($"[prueba_botin] {type.Name} lugar={type.Rule.Place} nulos={nulls} armas={weapons} ajenos={foreign} {(ok ? "OK" : "FALLO")}");
            }
            CheckWeapons();
        }

        // Un arma fuera del enum no la vería la regla de dos casillas; una no admitida no sale en el botín.
        private static void CheckWeapons()
        {
            var unknown = WeaponCatalog.Items.Where(d => !Enum.IsDefined(typeof(WeaponHash), d.Weapon)).Select(d => d.Id).ToList();
            int valid = WeaponCatalog.Items.Count(d => LootRoller.WeaponAllowed(d.Weapon));
            Diagnostics.StuckLog.Trace($"[prueba_botin] armas válidas={valid}/{WeaponCatalog.Items.Count} fuera_del_enum={string.Join(" ", unknown)} {(unknown.Count == 0 ? "OK" : "FALLO")}");
        }
    }
}
