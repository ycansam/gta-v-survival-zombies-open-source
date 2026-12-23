using GTA.Native;
using GTA.UI;

namespace UltimoRefugio.Scenario
{
    /// <summary>De noche todo es peor.</summary>
    internal static class Night
    {
        private const int From = 21, Until = 6;
        private static bool _announced;

        public static bool Is
        {
            get
            {
                int hour = Function.Call<int>(Hash.GET_CLOCK_HOURS);
                return hour >= From || hour < Until;
            }
        }

        public static void Announce()
        {
            bool now = Is;
            if (now == _announced) return;
            _announced = now;
            UltimoRefugio.Ui.Notices.Info(now ? "~r~Cae la noche.~s~ Ven mejor, corren más y son más." : "Amanece. Vuelven a estar torpes.");
        }
    }
}
