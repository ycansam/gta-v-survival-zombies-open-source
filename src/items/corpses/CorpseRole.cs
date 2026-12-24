using System.Collections.Generic;
using static UltimoRefugio.Items.LootGroup;

namespace UltimoRefugio.Items
{
    /// <summary>Qué fue en vida el muerto, según su modelo, y qué es razonable que lleve (datos puros).</summary>
    internal sealed class CorpseRole
    {
        public LootPlace Place = LootPlace.Infected;
        /// <summary>Probabilidad (%) de llevar algo del oficio y de llevar un objeto personal.</summary>
        public int Carry = 40, Personal = 8;
        /// <summary>Prenda propia del oficio; nula si ninguna.</summary>
        public string Uniform;
        public (LootGroup Group, float Factor)[] Groups;

        public float Factor(LootGroup group)
        {
            if (Groups == null) return 1f;
            foreach (var row in Groups)
                if (row.Group == group) return row.Factor;
            return 0f;
        }

        /// <summary>Lo que un cuerpo puede llevar encima: nada de bultos.</summary>
        public static bool Carries(ItemDef def) => def.Group != LootGroup.Building && def.Weight < 2f;

        public static readonly string[] PersonalItems = { "photo", "car_key", "watch", "jewels", "note_family", "safe_key" };

        private static readonly CorpseRole Civil = new CorpseRole();

        private static readonly Dictionary<string, CorpseRole> ByModel = new Dictionary<string, CorpseRole>
        {
            ["s_m_y_cop_01"] = new CorpseRole { Place = LootPlace.Police, Carry = 55, Uniform = "cloth_police",
                Groups = new[] { (Gear, 4f), (Ammo, 2f), (Medicine, 1f), (Electronic, 1f), (CommonGun, 0.2f) } },
            ["s_m_m_paramedic_01"] = new CorpseRole { Place = LootPlace.CarAmbulance, Carry = 65, Groups = new[] { (Medicine, 1f) } },
            ["s_m_y_construct_01"] = new CorpseRole { Place = LootPlace.Construction, Carry = 55, Uniform = "cloth_work",
                Groups = new[] { (Tool, 3f), (Melee, 1f), (Scrap, 1f), (Drink, 1f) } },
            ["a_m_m_farmer_01"] = new CorpseRole { Place = LootPlace.Camp, Carry = 50, Groups = new[] { (Food, 3f), (Tool, 2f), (Melee, 0.5f) } },
            ["a_m_m_business_01"] = new CorpseRole { Place = LootPlace.Office, Personal = 25,
                Groups = new[] { (Electronic, 2f), (Gear, 1f), (Drink, 1f) } },
            ["a_f_y_business_02"] = new CorpseRole { Place = LootPlace.Office, Personal = 25,
                Groups = new[] { (Electronic, 2f), (Gear, 1f), (Drink, 1f) } },
            ["a_m_m_tramp_01"] = new CorpseRole { Place = LootPlace.Abandoned, Personal = 3 },
            ["a_f_y_tourist_01"] = new CorpseRole { Place = LootPlace.CarCivil, Personal = 15,
                Groups = new[] { (Food, 2f), (Drink, 2f), (Gear, 1f), (LootGroup.Backpack, 0.5f) } },
        };

        public static IEnumerable<string> Models => ByModel.Keys;
        public static CorpseRole Of(string model) => model != null && ByModel.TryGetValue(model, out var role) ? role : Civil;
    }
}
