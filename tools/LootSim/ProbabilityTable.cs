using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UltimoRefugio.Containers;
using UltimoRefugio.Items;

namespace LootSim
{
    /// <summary>
    /// Vuelca las probabilidades exactas de cada objeto (`--tabla carpeta`): por tirada en cada lugar y por registro en
    /// cada fuente. Las cantidades de tiradas y vacíos repiten las de VehicleLoot, ContainerStore, LootTable y DeathDrops:
    /// si cambian allí, cambiarlas aquí.
    /// </summary>
    internal static class ProbabilityTable
    {
        private sealed class Source
        {
            public string Name;
            /// <summary>Probabilidad por tirada de cada objeto.</summary>
            public Dictionary<string, double> PerRoll;
            /// <summary>Cuántas tiradas y con qué probabilidad (lo que falta hasta 1 es vacío).</summary>
            public List<(int Rolls, double Chance)> Rolls;
            /// <summary>Extra seguro o casi: se combina como suceso aparte.</summary>
            public Dictionary<string, double> Extra = new Dictionary<string, double>();

            public double AtLeastOne(string id)
            {
                PerRoll.TryGetValue(id, out double p);
                Extra.TryGetValue(id, out double extra);
                double found = Rolls.Sum(r => r.Chance * (1 - Math.Pow(1 - p, r.Rolls)));
                return 1 - (1 - found) * (1 - extra);
            }
        }

        private static Dictionary<string, double> Group(LootPlace place, LootGroup group, float quality)
        {
            var pool = LootPools.For(place, group);
            var weights = pool.Select(d => (double)RarityInfo.Weight(d.Rarity) * (1 + quality * (int)d.Rarity)
                * RarityProfile.Factor(place, d.Rarity) * ItemAffinity.Factor(place, d.Id)).ToList();
            double total = weights.Sum();
            return pool.Select((d, i) => (d.Id, P: weights[i] / total)).ToDictionary(p => p.Id, p => p.P);
        }

        private static Dictionary<string, double> PerRoll(LootPlace place, float quality, Func<LootGroup, float> factor = null)
        {
            var rows = LootProfile.For(place).Where(r => factor == null || factor(r.Group) > 0f).ToList();
            if (factor != null && factor(LootGroup.Special) > 1f && rows.All(r => r.Group != LootGroup.Special))
                rows.Add((LootGroup.Special, 4f));
            double Weight((LootGroup Group, float Weight) r) => r.Weight * (factor?.Invoke(r.Group) ?? 1f) * LootRoller.Frequency(r.Group);
            double total = rows.Sum(Weight);
            var result = new Dictionary<string, double>();
            foreach (var row in rows)
                foreach (var item in Group(place, row.Group, quality))
                {
                    result.TryGetValue(item.Key, out double p);
                    result[item.Key] = p + Weight(row) / total * item.Value;
                }
            return result;
        }

        private static List<(int, double)> Between(int min, int max, double filled) =>
            Enumerable.Range(min, max - min + 1).Select(n => (n, filled / (max - min + 1))).ToList();

        private static IEnumerable<Source> Vehicles()
        {
            // 30 % vacío; 25 % ya rebuscado (la mitad de tiradas, mínimo 1).
            List<(int, double)> Rolls(int min, int max) => Between(min, max, 0.45)
                .Concat(Between(min, max, 0.25).Select(r => (Math.Max(1, r.Item1 / 2), r.Item2))).ToList();
            var cars = new[] { ("coche", LootPlace.CarCivil), ("deportivo", LootPlace.CarSport), ("furgoneta", LootPlace.CarVan),
                ("camión", LootPlace.Truck), ("policía", LootPlace.CarPolice), ("ambulancia", LootPlace.CarAmbulance), ("militar", LootPlace.CarMilitary) };
            var engine = new Source { Name = "Motor", PerRoll = Group(LootPlace.CarCivil, LootGroup.Mechanical, 0.2f)
                .Where(p => CompartmentRules.UnderHood(ItemCatalog.Get(p.Key))).ToDictionary(p => p.Key, p => p.Value), Rolls = Rolls(1, 2) };
            yield return engine;
            foreach (var (name, place) in cars)
            {
                var trunk = place == LootPlace.CarCivil ? LootPlace.CarTrunk : place;
                yield return new Source { Name = "Maletero " + name, PerRoll = PerRoll(trunk, 0.2f), Rolls = Rolls(2, 5) };
                yield return new Source { Name = "Guantera " + name, PerRoll = PerRoll(place, 0.2f, CompartmentRules.Glovebox), Rolls = Rolls(1, 3) };
                yield return new Source { Name = "Asientos " + name, PerRoll = PerRoll(place, 0.2f, CompartmentRules.FrontSeats)
                    .Where(p => CompartmentRules.OnSeat(ItemCatalog.Get(p.Key))).ToDictionary(p => p.Key, p => p.Value), Rolls = Rolls(1, 3) };
                yield return new Source { Name = "As. traseros " + name, PerRoll = PerRoll(place, 0.2f, CompartmentRules.RearSeats), Rolls = Rolls(1, 3) };
            }
        }

        private static Source Furniture(ContainerKind kind, LootPlace place, float quality)
        {
            var profile = ContainerProfile.Of(kind);
            place = profile.Place ?? place;
            float q = Math.Max(0f, Math.Min(1f, quality + profile.QualityBonus));
            return new Source { Name = $"{profile.Name} ({PlaceNames[place].ToLowerInvariant()})", PerRoll = PerRoll(place, q, profile.Factor), Rolls = Between(1, profile.MaxRolls, 1 - profile.Empty) };
        }

        private static Source Crate(string name, LootPlace place, float quality)
        {
            var source = new Source { Name = "Caja " + name, PerRoll = PerRoll(place, quality, g => CrateRules.Factor(place, g)), Rolls = Between(2, 4, 1) };
            if (!CrateRules.Armed(place)) return source;
            var (melee, pistol) = CrateRules.WeaponShares(place);
            foreach (var item in Group(place, LootGroup.Ammo, quality)) source.Extra[item.Key] = item.Value;
            foreach (var (group, share) in new[] { (LootGroup.Melee, melee), (LootGroup.CommonGun, pistol), (LootGroup.RareGun, 100 - melee - pistol) })
                foreach (var item in Group(place, group, quality)) source.Extra[item.Key] = item.Value * share / 100.0;
            return source;
        }

        private static Source Corpse(string name, string model)
        {
            var role = CorpseRole.Of(model);
            var source = new Source { Name = "Cadáver " + name, PerRoll = PerRoll(role.Place, 0.1f, role.Factor)
                .Where(p => CorpseRole.Carries(ItemCatalog.Get(p.Key))).ToDictionary(p => p.Key, p => p.Value), Rolls = Between(1, 1, role.Carry / 100.0) };
            foreach (var id in CorpseRole.PersonalItems) source.Extra[id] = role.Personal / 100.0 / CorpseRole.PersonalItems.Length;
            return source;
        }

        private static IEnumerable<Source> Searches() => Vehicles().Concat(new[]
        {
            Furniture(ContainerKind.Fridge, LootPlace.Kitchen, 0.3f), Furniture(ContainerKind.Freezer, LootPlace.Kitchen, 0.3f),
            Furniture(ContainerKind.MedicineCabinet, LootPlace.Bathroom, 0.3f), Furniture(ContainerKind.Wardrobe, LootPlace.Bedroom, 0.3f),
            Furniture(ContainerKind.Drawers, LootPlace.Bedroom, 0.3f), Furniture(ContainerKind.Cabinet, LootPlace.Home, 0.3f),
            Furniture(ContainerKind.Shelf, LootPlace.Shop, 0.4f), Furniture(ContainerKind.Table, LootPlace.Home, 0.3f),
            Furniture(ContainerKind.Desk, LootPlace.Office, 0.4f), Furniture(ContainerKind.Bin, LootPlace.Office, 0.4f),
            Furniture(ContainerKind.Locker, LootPlace.Locker, 0.4f), Furniture(ContainerKind.Box, LootPlace.Warehouse, 0.5f),
            Furniture(ContainerKind.Luggage, LootPlace.Motel, 0.3f), Furniture(ContainerKind.Safe, LootPlace.Home, 0.3f),
            Crate("comida", LootPlace.Supermarket, 0.3f), Crate("medicinas", LootPlace.Pharmacy, 0.3f), Crate("hospital", LootPlace.Hospital, 0.3f),
            Crate("materiales", LootPlace.Workshop, 0.3f), Crate("armería", LootPlace.Armory, 0.3f),
            Crate("comisaría", LootPlace.Police, 0.6f), Crate("militar", LootPlace.Military, 0.9f),
            Corpse("corriente", null), Corpse("policía", "s_m_y_cop_01"), Corpse("sanitario", "s_m_m_paramedic_01"),
            Corpse("obrero", "s_m_y_construct_01"), Corpse("granjero", "a_m_m_farmer_01"), Corpse("oficinista", "a_m_m_business_01"),
            Corpse("vagabundo", "a_m_m_tramp_01"), Corpse("turista", "a_f_y_tourist_01"),
        });

        private static readonly Dictionary<LootPlace, string> PlaceNames = new Dictionary<LootPlace, string>
        {
            [LootPlace.Home] = "Casa",
            [LootPlace.Supermarket] = "Supermercado",
            [LootPlace.Pharmacy] = "Farmacia",
            [LootPlace.Hospital] = "Hospital",
            [LootPlace.Workshop] = "Taller",
            [LootPlace.Garage] = "Garaje",
            [LootPlace.Shop] = "Tienda",
            [LootPlace.Office] = "Oficina",
            [LootPlace.Police] = "Comisaría",
            [LootPlace.Military] = "Militar",
            [LootPlace.Bunker] = "Búnker",
            [LootPlace.Station] = "Gasolinera",
            [LootPlace.Warehouse] = "Almacén",
            [LootPlace.Other] = "Otro",
            [LootPlace.CarCivil] = "Coche",
            [LootPlace.CarAmbulance] = "Ambulancia",
            [LootPlace.CarPolice] = "Coche policía",
            [LootPlace.CarMilitary] = "Vehículo militar",
            [LootPlace.Truck] = "Camión",
            [LootPlace.CarIndustrial] = "Vehículo industrial",
            [LootPlace.Infected] = "Infectado",
            [LootPlace.Soldier] = "Soldado",
            [LootPlace.CarTrunk] = "Maletero civil",
            [LootPlace.FireStation] = "Bomberos",
            [LootPlace.Bar] = "Bar",
            [LootPlace.Motel] = "Motel",
            [LootPlace.Government] = "Edificio oficial",
            [LootPlace.Abandoned] = "Abandonado",
            [LootPlace.Armory] = "Armería",
            [LootPlace.ClothingStore] = "Tienda de ropa",
            [LootPlace.Textile] = "Textil",
            [LootPlace.Locker] = "Taquilla",
            [LootPlace.Restaurant] = "Restaurante",
            [LootPlace.Construction] = "Obra",
            [LootPlace.Camp] = "Campamento",
            [LootPlace.CarSport] = "Deportivo",
            [LootPlace.MilBarracks] = "Barracón militar",
            [LootPlace.MilArmory] = "Armería militar",
            [LootPlace.MilDepot] = "Depósito militar",
            [LootPlace.MilOffice] = "Oficina militar",
            [LootPlace.Kitchen] = "Cocina",
            [LootPlace.Bathroom] = "Baño",
            [LootPlace.Bedroom] = "Dormitorio",
            [LootPlace.Factory] = "Fábrica",
            [LootPlace.CarVan] = "Furgoneta",
            [LootPlace.Strongbox] = "Caja fuerte",
        };

        public static void Write(string folder)
        {
            var places = Enum.GetValues(typeof(LootPlace)).Cast<LootPlace>().ToList();
            var perPlace = places.Select(p => PerRoll(p, 0.3f)).ToList();
            var searches = Searches().ToList();
            var bySearch = Build("Probabilidad de que salga al menos uno al registrar (%)",
                "Cuenta los vacíos y el número de tiradas. botin.ini a 1, sin tope de épicos ni factor de zona. Muebles: calidad de ejemplo.",
                searches.Select(s => s.Name).ToList(), (id, i) => searches[i].AtLeastOne(id));
            var byRoll = Build("Reparto de una tirada según el lugar (%)",
                "Qué objeto sale cada vez que se sortea algo en ese lugar (calidad 0,3). Cada columna suma 100. Vale para suelo e interiores.",
                places.Select(p => PlaceNames[p]).ToList(), (id, i) => perPlace[i].TryGetValue(id, out double p) ? p : 0);
            Csv(Path.Combine(folder, "por_registro.csv"), bySearch);
            Csv(Path.Combine(folder, "por_tirada.csv"), byRoll);
            File.WriteAllText(Path.Combine(folder, "probabilidades.html"), TableHtml.Page(new[] { bySearch, byRoll }), new UTF8Encoding(true));
        }

        private static TableHtml.Table Build(string title, string note, List<string> columns, Func<string, int, double> value) =>
            new TableHtml.Table
            {
                Title = title, Note = note, Columns = columns,
                Rows = ItemCatalog.Items.OrderBy(d => d.Group).ThenBy(d => d.Rarity).ThenBy(d => d.Name)
                    .Select(d => (new[] { d.Name, CategoryNames.Of(d.Category), RarityInfo.Name(d.Rarity) },
                        columns.Select((_, i) => value(d.Id, i)).ToArray()))
                    .Where(r => r.Item2.Any(v => v > 0)).ToList(),
            };

        // Para Excel en español: punto y coma y coma decimal.
        private static void Csv(string path, TableHtml.Table table)
        {
            var spanish = CultureInfo.GetCultureInfo("es-ES");
            var text = new StringBuilder("Objeto;Grupo;Rareza;" + string.Join(";", table.Columns) + "\n");
            foreach (var row in table.Rows)
                text.Append(string.Join(";", row.Labels) + ";" + string.Join(";", row.Values.Select(v => (100 * v).ToString("0.###", spanish))) + "\n");
            File.WriteAllText(path, text.ToString(), new UTF8Encoding(true));
        }
    }
}
