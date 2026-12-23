using System.Collections.Generic;
using UltimoRefugio.Items;
using static UltimoRefugio.Items.LootPlace;

namespace UltimoRefugio.Enterables
{
    /// <summary>
    /// Sitios del mundo base con puerta fija. La puerta sale de las zonas de saqueo del mod (entradas aproximadas, sin verificar);
    /// el interior real se busca tras ella al entrar y, si no hay, se usa uno prestado.
    /// </summary>
    internal static class EnterableTable
    {
        public static IEnumerable<EnterableSite> Build()
        {
            var list = new List<EnterableSite>();
            void Add(string id, string name, LootPlace place, float x, float y, float z, float quality, int infected) =>
                list.Add(new EnterableSite
                {
                    Id = id, Name = name, Place = place, Door = new GTA.Math.Vector3(x, y, z), Quality = quality, Infected = infected,
                });
            // Tiendas y licorerías: comida y bebida, poco raro.
            Add("t247_strawberry", "el 24/7 de Strawberry", Supermarket, 25.7f, -1347.3f, 29.5f, 0.25f, 1);
            Add("t247_davis", "el 24/7 de Davis", Supermarket, -47.3f, -1757.5f, 29.4f, 0.25f, 1);
            Add("t247_vinewood", "el 24/7 de Vinewood", Supermarket, 373.9f, 326.9f, 103.6f, 0.3f, 1);
            Add("lic_mirror", "la licorería de Mirror Park", Shop, 1135.8f, -982.3f, 46.4f, 0.3f, 1);
            Add("t247_littleseoul", "el 24/7 de Little Seoul", Supermarket, -707.4f, -914.3f, 19.2f, 0.25f, 1);
            Add("lic_delperro", "la licorería de Del Perro", Shop, -1222f, -908.3f, 12.3f, 0.3f, 1);
            Add("t247_sandy", "el 24/7 de Sandy Shores", Supermarket, 1961f, 3741f, 32f, 0.25f, 1);
            Add("t247_harmony", "el 24/7 de Harmony", Supermarket, 547f, 2671f, 42f, 0.25f, 1);
            Add("t247_grapeseed", "el 24/7 de Grapeseed", Supermarket, 1698f, 4924f, 42f, 0.25f, 1);
            Add("t247_paleto", "el 24/7 de Paleto Bay", Supermarket, 1729f, 6414f, 35f, 0.25f, 1);
            // Hospitales: medicinas, algo más raro y más infectados.
            Add("hosp_pillbox", "el hospital Pillbox", Hospital, 298.6f, -584.5f, 43.3f, 0.55f, 4);
            Add("hosp_central", "el hospital Central", Hospital, 340f, -1396f, 32f, 0.5f, 4);
            Add("hosp_zonah", "el hospital Mount Zonah", Hospital, -450f, -340f, 34f, 0.55f, 4);
            Add("hosp_sandy", "la clínica de Sandy Shores", Hospital, 1839f, 3673f, 34f, 0.4f, 3);
            Add("hosp_paleto", "la clínica de Paleto", Hospital, -247f, 6331f, 32f, 0.4f, 3);
            // Armerías y comisarías: munición, armas y mochilas tácticas; lo más raro.
            Add("ammu_adams", "la armería de Adams Apple", Armory, 17f, -1113f, 29.8f, 0.8f, 2);
            Add("ammu_latigo", "la armería de Hawick", Armory, 252f, -50f, 69.9f, 0.8f, 2);
            Add("ammu_morningwood", "la armería de Morningwood", Armory, -1306f, -394f, 36.7f, 0.8f, 2);
            Add("ammu_sandy", "la armería de Sandy Shores", Armory, 1693f, 3760f, 34.7f, 0.75f, 2);
            Add("ammu_paleto", "la armería de Paleto", Armory, -330f, 6083f, 31.5f, 0.75f, 2);
            Add("poli_missionrow", "la comisaría de Mission Row", Police, 434.7f, -982f, 30.7f, 0.75f, 4);
            Add("poli_vespucci", "la comisaría de Vespucci", Police, -1096f, -845f, 19f, 0.7f, 3);
            Add("poli_sandy", "la comisaría de Sandy Shores", Police, 1855.1f, 3683.5f, 33.3f, 0.65f, 3);
            Add("poli_paleto", "la comisaría de Paleto", Police, -443.5f, 6016.3f, 31.7f, 0.65f, 3);
            Add("poli_davis", "la comisaría de Davis", Police, 360f, -1584f, 29.3f, 0.7f, 3);
            // Casas con interior propio del modo historia.
            Add("casa_franklin1", "la casa de Strawberry", Home, -14f, -1440f, 31.1f, 0.45f, 2);
            Add("casa_michael", "la mansión de Rockford Hills", Home, -815f, 178.5f, 72.2f, 0.6f, 2);
            Add("casa_franklin2", "la casa de Vinewood Hills", Home, 7.4f, 537.6f, 176f, 0.6f, 2);
            Add("apto_floyd", "el apartamento de Vespucci", Home, -1150.7f, -1520.7f, 10.6f, 0.35f, 1);
            // Talleres y garajes: piezas, herramientas y combustible.
            Add("taller_burton", "el taller de Burton", Garage, -365f, -131f, 38.4f, 0.35f, 1);
            Add("taller_harmony", "el taller de Harmony", Garage, 1175f, 2640f, 37.8f, 0.3f, 1);
            Add("taller_aeropuerto", "el taller del aeropuerto", Garage, -1155f, -2006f, 13.2f, 0.35f, 1);
            Add("taller_lamesa", "el taller de La Mesa", Workshop, 731f, -1088f, 22.2f, 0.35f, 1);
            return list;
        }
    }
}
