using GTA.Math;

namespace Rodaje
{
    /// <summary>La escaleta rodada: cada Id es el nombre de la toma que usa tools/trailer/montar.py.</summary>
    internal static class ShotList
    {
        // Sin plano en el centro (195,-934): ajustar a la calle metía la cámara en un aparcamiento subterráneo.
        private static readonly Vector3 Downtown = new Vector3(195f, -934f, 30f);
        private static readonly Vector3 Vinewood = new Vector3(300f, 190f, 104f);
        private static readonly Vector3 DelPerro = new Vector3(-1390f, -590f, 30f);
        private static readonly Vector3 Highway = new Vector3(1990f, 2850f, 46f);
        private static readonly Vector3 Sandy = new Vector3(1855f, 3685f, 34f);
        private static readonly Vector3 Airfield = new Vector3(1700f, 3270f, 41f);
        private static readonly Vector3 Paleto = new Vector3(-150f, 6300f, 31f);

        private static Pose P(float angle, float distance, float height, float look, float fov) =>
            new Pose(angle, distance, height, look, fov);

        private static Shot S(string id, Vector3 place, int hour, string weather, Anchor anchor, Act act,
            Pose from, Pose to, int crowd = 0, float seconds = 8f) => new Shot
            {
                Id = id, Place = place, Hour = hour, Weather = weather, Anchor = anchor, Act = act,
                From = from, To = to, Crowd = crowd, Seconds = seconds
            };

        public static readonly Shot[] All =
        {
            // 1. El mundo ha caído
            S("01_ciudad_aerea", Vinewood, 7, "FOGGY", Anchor.Place, Act.Hidden, P(0, 70, 45, 4, 45), P(35, 55, 32, 4, 45), 0, 10f),
            S("02_carretera_vacia", Highway, 7, "FOGGY", Anchor.Place, Act.Hidden, P(180, 30, 2, 2, 40), P(180, 8, 3.5f, 2, 40)),
            S("03_calle_abandonada", Vinewood, 18, "OVERCAST", Anchor.Place, Act.Hidden, P(90, 14, 1.2f, 2, 50), P(60, 12, 4, 2, 50)),
            S("04_decorado", DelPerro, 19, "CLOUDS", Anchor.Place, Act.Hidden, P(220, 12, 1, 1, 42), P(260, 12, 6, 1, 42)),
            // 2. La infección
            S("05_primer_plano", Downtown, 18, "OVERCAST", Anchor.Infected, Act.Hidden, P(10, 1.6f, 0.5f, 0.6f, 35), P(-10, 1.1f, 0.6f, 0.65f, 32), 8),
            S("06_grupo_calle", Vinewood, 18, "OVERCAST", Anchor.Infected, Act.Hidden, P(0, 9, 0.3f, 0.8f, 40), P(25, 6, 1, 0.8f, 40), 16),
            S("07_horda_aerea", DelPerro, 19, "CLOUDS", Anchor.Place, Act.Stand, P(0, 28, 22, 1, 50), P(70, 22, 14, 1, 50), 30, 9f),
            S("08_nuca_infectado", Sandy, 20, "FOGGY", Anchor.Infected, Act.Stand, P(175, 2.2f, 0.9f, 0.7f, 45), P(160, 1.8f, 0.8f, 0.7f, 45), 10),
            // 3. Supervivencia
            S("09_explorar", Sandy, 17, "CLEAR", Anchor.Player, Act.Walk, P(165, 3.2f, 0.8f, 0.6f, 45), P(195, 3, 0.9f, 0.6f, 45), 4),
            S("10_conducir", Highway, 18, "CLOUDS", Anchor.Car, Act.Drive, P(150, 9, 2.2f, 0.8f, 50), P(100, 6, 0.6f, 0.8f, 50), 0, 10f),
            S("11_campamento", Airfield, 20, "CLEAR", Anchor.Place, Act.Hidden, P(30, 34, 14, 2, 45), P(80, 24, 7, 2, 45), 0, 9f),
            S("12_noche_faros", Highway, 5, "CLEAR", Anchor.Car, Act.Drive, P(10, 9, 0.5f, 0.7f, 40), P(40, 7, 1.2f, 0.7f, 40), 0, 10f),
            // 4. La experiencia
            S("13_dron_carretera", Highway, 17, "CLOUDS", Anchor.Car, Act.Drive, P(180, 14, 7, 1, 55), P(180, 9, 3.5f, 1, 55), 6, 10f),
            S("14_encuentro", Paleto, 19, "OVERCAST", Anchor.Player, Act.Stand, P(20, 4, 0.3f, 0.6f, 40), P(-20, 5, 1.5f, 0.6f, 40), 14, 9f),
            S("15_hombro_disparo", Sandy, 18, "OVERCAST", Anchor.Player, Act.Shoot, P(162, 2, 0.8f, 0.6f, 48), P(150, 2.4f, 0.9f, 0.6f, 48), 12, 10f),
            // 5. Caos
            S("16_huida", Downtown, 20, "THUNDER", Anchor.Player, Act.Run, P(0, 4.5f, 0.2f, 0.5f, 50), P(15, 4, 0.5f, 0.5f, 50), 24),
            S("17_multitud_baja", DelPerro, 20, "THUNDER", Anchor.Infected, Act.Stand, P(0, 3.5f, -0.6f, 0.6f, 55), P(-20, 3, -0.5f, 0.7f, 55), 30),
            S("18_combate_frontal", Sandy, 21, "THUNDER", Anchor.Player, Act.Shoot, P(30, 3, 0.4f, 0.5f, 42), P(-15, 3.5f, 0.6f, 0.5f, 42), 16),
            // 6. Revelación final
            S("19_final", Vinewood, 6, "CLOUDS", Anchor.Player, Act.Stand, P(180, 3.5f, 0.7f, 0.8f, 45), P(180, 26, 16, 0, 55), 20, 12f),
        };
    }
}
