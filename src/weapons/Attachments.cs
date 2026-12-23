using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Weapons
{
    /// <summary>
    /// Une cada objeto accesorio con el componente que le toca al arma de la mano. Un accesorio solo
    /// vale si ese arma lo admite (lo decide el propio juego), así que no hay combinaciones inventadas.
    /// </summary>
    internal static class Attachments
    {
        private sealed class Kind
        {
            public string ItemId;
            public Func<string, bool> Matches;
        }

        private static readonly Kind[] Kinds =
        {
            new Kind { ItemId = "att_suppressor", Matches = n => n.Contains("Supp") },
            new Kind { ItemId = "att_light", Matches = n => n.Contains("Flsh") },
            new Kind { ItemId = "att_grip", Matches = n => n.Contains("AfGrip") },
            new Kind { ItemId = "att_scope", Matches = n => n.Contains("Scope") && (n.Contains("Medium") || n.Contains("Large") || n.Contains("Max")) },
            new Kind { ItemId = "att_holo", Matches = n => n.Contains("Scope") && (n.Contains("Macro") || n.Contains("Small")) },
            new Kind { ItemId = "att_mag", Matches = n => n.Contains("Clip02") || n.Contains("Clip03") },
        };

        private static readonly Dictionary<string, uint[]> Candidates = Kinds.ToDictionary(k => k.ItemId,
            k => Enum.GetNames(typeof(WeaponComponentHash)).Where(k.Matches)
                .Select(n => (uint)(WeaponComponentHash)Enum.Parse(typeof(WeaponComponentHash), n)).Distinct().ToArray());

        public static bool IsAttachment(string itemId) => Candidates.ContainsKey(itemId);

        /// <summary>El componente que este arma admite para el accesorio, o 0 si no es compatible.</summary>
        public static uint ComponentFor(string itemId, uint weapon) =>
            Candidates.TryGetValue(itemId, out var options)
                ? options.FirstOrDefault(c => Function.Call<bool>(Hash.DOES_WEAPON_TAKE_WEAPON_COMPONENT, weapon, c))
                : 0u;

        /// <summary>Accesorios que lleva puestos el arma, como (objeto, componente).</summary>
        public static List<(string ItemId, uint Component)> Worn(Ped ped, uint weapon)
        {
            var worn = new List<(string, uint)>();
            foreach (var pair in Candidates)
                foreach (uint component in pair.Value)
                    if (Function.Call<bool>(Hash.DOES_WEAPON_TAKE_WEAPON_COMPONENT, weapon, component)
                        && Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON_COMPONENT, ped, weapon, component))
                    { worn.Add((pair.Key, component)); break; }
            return worn;
        }
    }
}
