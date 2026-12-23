namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>Modelo del juego de cada papel.</summary>
    internal static class CastModels
    {
        public static string Of(Role role)
        {
            switch (role)
            {
                case Role.Wife: return "a_f_y_hipster_04";
                case Role.Daniel: return "a_m_m_hillbilly_01";
                case Role.Marta: return "a_f_y_hiker_01";
                case Role.Director: return "a_m_m_business_01";
                case Role.Scientist: return "s_m_m_scientist_01";
                case Role.Patient: return "a_m_y_acult_02";
                case Role.Guard: return "s_m_m_highsec_01";
                case Role.Survivor: return "a_m_m_hillbilly_02";
                case Role.Civilian: return "a_m_y_downtown_01";
                case Role.Intruder: return "a_m_m_tramp_01";
                default: return "a_c_rottweiler";
            }
        }
    }
}
