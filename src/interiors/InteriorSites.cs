using System.Collections.Generic;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Items;

namespace UltimoRefugio.Interiors
{
    internal sealed class InteriorSite
    {
        public InteriorSite(string name, float x, float y, float z, LootKind loot, LootPlace place, int infected, params string[] ipls)
        {
            Name = name;
            Inside = new Vector3(x, y, z);
            Loot = loot;
            Place = place;
            Infected = infected;
            Ipls = ipls;
        }

        public string Name { get; }
        public Vector3 Inside { get; }
        public LootKind Loot { get; }
        /// <summary>Tipo de botín del sitio si hay que prestarle un interior.</summary>
        public LootPlace Place { get; }
        public int Infected { get; }
        public string[] Ipls { get; }
    }

    /// <summary>
    /// Interiores del modo historia en su sitio del mapa. Coordenadas e IPL de la tabla de alt:V
    /// (docs.altv.mp/gta/articles/references/interiors-and-locations.html).
    /// </summary>
    internal static class InteriorSites
    {
        public static readonly IReadOnlyList<InteriorSite> All = new[]
        {
            new InteriorSite("la fábrica", 716.84f, -962.05f, 31.59f, LootKind.Materiales, LootPlace.Warehouse, 4, "id2_14_during1", "id2_14_during_door"),
            new InteriorSite("LifeInvader", -1047.9f, -233f, 39f, LootKind.Materiales, LootPlace.Office, 4, "facelobby"),
            new InteriorSite("la joyería", -630.07f, -236.332f, 38.057f, LootKind.Materiales, LootPlace.Shop, 3, "post_hiest_unload"),
            new InteriorSite("el concesionario", -54.3f, -1109.377f, 26.436f, LootKind.Materiales, LootPlace.Garage, 3, "shr_int"),
            new InteriorSite("el FIB", 110.4f, -744.2f, 45.75f, LootKind.Policia, LootPlace.Office, 5, "FIBlobby"),
            new InteriorSite("la morgue", 275.446f, -1361.11f, 24.538f, LootKind.Medicinas, LootPlace.Hospital, 5, "coronertrash", "Coroner_Int_On"),
            new InteriorSite("el tráiler", 1975.552f, 3820.538f, 33.448f, LootKind.Comida, LootPlace.Home, 2, "TrevorsMP"),
            new InteriorSite("la oficina", -1005.84f, -478.92f, 50.027f, LootKind.Comida, LootPlace.Office, 3),
            new InteriorSite("el almacén del puerto", 136.515f, -2203.149f, 7.309f, LootKind.Armas, LootPlace.Warehouse, 3),
            new InteriorSite("la casa", 1273.9f, -1719.305f, 54.771f, LootKind.Comida, LootPlace.Home, 2),
        };
    }
}
