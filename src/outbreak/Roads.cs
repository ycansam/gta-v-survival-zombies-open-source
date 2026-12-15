using System;
using GTA.Math;

namespace UltimoRefugio.Scenario
{
    /// <summary>Direcciones a partir del rumbo de una calle.</summary>
    internal static class Roads
    {
        public static Vector3 Across(float heading)
        {
            double r = heading * Math.PI / 180.0;
            return new Vector3((float)Math.Cos(r), (float)Math.Sin(r), 0f);
        }

        public static Vector3 Along(float heading)
        {
            double r = heading * Math.PI / 180.0;
            return new Vector3(-(float)Math.Sin(r), (float)Math.Cos(r), 0f);
        }
    }
}
