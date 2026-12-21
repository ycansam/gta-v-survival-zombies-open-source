using System.Globalization;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Vehicles
{
    /// <summary>La pintura apocalíptica del mecánico, para guardarla y volver a ponerla.</summary>
    internal static class VehicleMods
    {
        /// <summary>«r;g;b» si el coche lleva color propio; vacío si no.</summary>
        public static string PaintOf(Vehicle vehicle)
        {
            if (!Function.Call<bool>(Hash.GET_IS_VEHICLE_PRIMARY_COLOUR_CUSTOM, vehicle)) return "";
            var r = new OutputArgument();
            var g = new OutputArgument();
            var b = new OutputArgument();
            Function.Call(Hash.GET_VEHICLE_CUSTOM_PRIMARY_COLOUR, vehicle, r, g, b);
            return string.Format(CultureInfo.InvariantCulture, "{0};{1};{2}", r.GetResult<int>(), g.GetResult<int>(), b.GetResult<int>());
        }

        public static void Repaint(Vehicle vehicle, string paint)
        {
            var p = (paint ?? "").Split(';');
            if (p.Length != 3 || !int.TryParse(p[0], out int r) || !int.TryParse(p[1], out int g) || !int.TryParse(p[2], out int b)) return;
            Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, vehicle, r, g, b);
        }
    }
}
