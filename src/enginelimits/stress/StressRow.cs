using System;
using System.Globalization;

namespace UltimoRefugio.EngineLimits.Stress
{
    /// <summary>Una medida de la prueba y su línea de CSV.</summary>
    internal sealed class StressRow
    {
        public const string Header = "fecha,etiqueta,plugin,tipo,fase,objetivo,creados,peds,cap_peds,vehiculos,cap_vehiculos,objetos,cap_objetos,media_ms,p95_ms,p99_ms,max_ms,ram_mb,vram_mb,motivo";

        public DateTime Time;
        public string Label, Plugin, Kind, Phase, Reason;
        public int Target, Created, Peds, PedCapacity, Vehicles, VehicleCapacity, Props, PropCapacity;
        public float Mean, P95, P99, Max;
        public long RamMb, VramMb;

        public string Csv() => string.Join(",",
            Time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), Clean(Label), Clean(Plugin), Clean(Kind), Clean(Phase),
            N(Target), N(Created), N(Peds), N(PedCapacity), N(Vehicles), N(VehicleCapacity), N(Props), N(PropCapacity),
            F(Mean), F(P95), F(P99), F(Max), N(RamMb), N(VramMb), Clean(Reason));

        private static string N(long v) => v.ToString(CultureInfo.InvariantCulture);
        private static string F(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
        private static string Clean(string text) => (text ?? "").Replace(',', ';').Replace('\n', ' ').Replace('\r', ' ');
    }
}
