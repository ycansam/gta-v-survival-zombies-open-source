using System;
using System.Collections.Generic;
using UltimoRefugio.Campaign;

namespace CampaignSim
{
    /// <summary>Vehículos de misión únicos: no se crea otro si existe o se recuerda, y las copias antiguas se limpian.</summary>
    internal static class Rides
    {
        public static void Check(List<string> errors)
        {
            void Need(bool ok, string what) { if (!ok) errors.Add("vehículos de misión: " + what); }
            Need(MissionRides.Choose(true, true, false, true) == RideChoice.Use, "vivo y se crea otro");
            Need(MissionRides.Choose(true, false, false, true) == RideChoice.Wait, "recordado lejos y se crea otro");
            Need(MissionRides.Choose(true, false, false, false) == RideChoice.Create, "no existe y no se crea");
            Need(MissionRides.Choose(true, true, true, true) == RideChoice.Create, "destruido y no se repone");

            Func<string, int> hash = model => model == "sandking" ? 1 : 2;
            var data = new Dictionary<string, string>
            {
                ["campana"] = "2;5;2", ["mycar"] = "mio", ["incar"] = "mio",
                ["cars"] = "lejos|1|-569;-1215;17;0|9|9,copia|1|-1899;2037;140;0|9|9,cargada|1|-1880;2030;140;0|9|9,"
                    + "mio|1|-1896;2025;140;0|9|9,otro|7|-1895;2020;140;0|9|9",
                ["stash:copia:R"] = "4;10;", ["stash:cargada:T"] = "18;100;scrap:1:0:", ["stash:mio:T"] = "18;100;",
            };
            MissionRides.Adopt(data, hash);
            string cars = data["cars"];
            Need(data["mycar"] == "mision-furgo" && data["incar"] == "mision-furgo", "el personal no pasa a ser el de la misión");
            Need(cars.Contains("mision-furgo|1|-1896") && !cars.Contains("copia") && !data.ContainsKey("stash:copia:R"), "queda una copia");
            Need(cars.Contains("lejos") && cars.Contains("cargada") && cars.Contains("otro"), "borra coches que no son copias");
            Need(data.ContainsKey("stash:mision-furgo:T"), "se pierde el maletero");
            MissionRides.Adopt(data, hash);
            Need(data["cars"] == cars, "la limpieza se repite");

            var vehicles = new List<VehicleMark> { new VehicleMark { Id = "furgo", Model = "sandking" } };
            Need(MissionRides.RideIndex("1:9:9:mision-furgo", vehicles, hash) == 0, "no reconoce el suyo");
            Need(MissionRides.RideIndex("1:9:9:lejos", vehicles, hash) < 0, "confunde un coche propio con el de la misión");
        }
    }
}
