using System.Collections.Generic;
using System.Linq;
using GTA.Math;
using UltimoRefugio.Items;

namespace UltimoRefugio.Enterables
{
    /// <summary>
    /// Interiores prestados para los sitios sin interior utilizable, por tipo de sitio. Los nombrados como ymap son filas I de
    /// mlo.txt (posiciones leídas del juego; sirven para hallar el suelo de sus habitaciones); la morgue y la oficina salen de la
    /// tabla de alt:V (docs.altv.mp/gta/articles/references/interiors-and-locations.html).
    /// </summary>
    internal static class SubstituteInteriors
    {
        private static readonly InteriorDef[] Shops =
        {
            Def("lr_sc1_03_interior_v_shop_247_milo_", "tienda", 27.25f, -1343.68f, 28.5f),
            Def("lr_cs6_01_interior_v_shop_247_milo_", "tienda", 546.78f, 2667.38f, 41.16f),
        };

        private static readonly InteriorDef[] Police = { Of(SiteInteriors.PoliceHub), Of(SiteInteriors.Sheriff), Of(SiteInteriors.Sheriff2) };

        private static readonly InteriorDef[] Armories =
        {
            Def("hei_dt1_22_interior_v_gun_milo_", "armeria", 10.91f, -1105.66f, 28.8f),
            Def("hei_hw1_07_interior_v_gun2_milo_", "armeria", 247.37f, -47.25f, 68.94f),
        };

        private static readonly InteriorDef[] Hospitals =
        {
            Def("alt_morgue", "hospital", 275.446f, -1361.11f, 24.538f, "coronertrash", "Coroner_Int_On"),
            Of(SiteInteriors.Hospital),
        };

        private static readonly InteriorDef[] Homes = { Of(SiteInteriors.Apartment), Of(SiteInteriors.Franklin) };

        private static readonly InteriorDef[] Garages =
        {
            Of(SiteInteriors.Garage),
            Def("apa_bt1_02_interior_v_carmod_milo_", "taller", -342.73f, -131.94f, 38.04f),
        };

        private static readonly InteriorDef[] Workshops =
        {
            Def("apa_bt1_02_interior_v_carmod_milo_", "taller", -342.73f, -131.94f, 38.04f),
            Def("lr_cs6_03_interior_v_carmod3_milo_", "taller", 1174.97f, 2641.4f, 36.75f),
        };

        private static readonly InteriorDef[] Warehouses =
        {
            Def("hei_po1_08_interior_po1_08_warehouseint1", "almacen", 137.33f, -3092.66f, 7.8f),
        };

        private static readonly InteriorDef[] Offices =
        {
            Def("alt_oficina", "oficina", -1005.84f, -478.92f, 50.027f),
        };

        /// <summary>Candidatos del mismo tipo, el más cercano a la puerta primero; nunca se cambia de tipo.</summary>
        public static IEnumerable<InteriorDef> For(LootPlace place, Vector3 door) =>
            Pool(place).OrderBy(d => d.Center.DistanceTo2D(door));

        private static InteriorDef[] Pool(LootPlace place)
        {
            switch (place)
            {
                case LootPlace.Supermarket:
                case LootPlace.Shop:
                case LootPlace.Station: return Shops;
                case LootPlace.Police: return Police;
                case LootPlace.Armory: return Armories;
                case LootPlace.Hospital: return Hospitals;
                case LootPlace.Garage: return Garages;
                case LootPlace.Workshop: return Workshops;
                case LootPlace.Warehouse: return Warehouses;
                case LootPlace.Office: return Offices;
                case LootPlace.Home:
                case LootPlace.Motel: return Homes;
                default: return new InteriorDef[0];
            }
        }

        private static InteriorDef Of(InteriorPoint point) => EnterableCatalog.ToDef(point);

        private static InteriorDef Def(string id, string type, float x, float y, float z, params string[] ipls) =>
            new InteriorDef { Id = id, Name = id, Type = type, Center = new Vector3(x, y, z), Ipls = ipls, Playable = true, Origin = "prestado" };
    }
}
