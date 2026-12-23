namespace UltimoRefugio.Campaign
{
    /// <summary>
    /// Sitios de la campaña. Los que ya usaba el mod (Franklin, 24/7, hospital, laboratorios, aeropuerto) salen de su config;
    /// el resto son coordenadas aproximadas, pendientes de confirmar en juego (ver docs/sistemas/campana).
    /// </summary>
    internal static class Places
    {
        // Casa de Franklin (Strawberry)
        public static readonly Spot Sofa = new Spot(-12.6f, -1439.6f, 30.15f, 90f);
        public static readonly Spot Living = new Spot(-14.2f, -1438.6f, 30.15f, 180f);
        public static readonly Spot Kitchen = new Spot(-10.4f, -1436.4f, 30.15f, 0f);
        public static readonly Spot Window = new Spot(-15.8f, -1440.6f, 30.15f, 180f);
        public static readonly Spot Bedroom = new Spot(-17.4f, -1436.8f, 30.15f, 90f);
        public static readonly Spot DoorIn = new Spot(-14.3f, -1440.8f, 30.15f, 180f);
        public static readonly Spot DoorOut = new Spot(-14.3f, -1445f, 30.2f, 180f);
        public static readonly Spot Street = new Spot(-20f, -1456f, 29.8f, 270f);
        public static readonly Spot Alley = new Spot(-62.5f, -1467.5f, 31.2f, 90f);
        public static readonly Spot Corner = new Spot(-121f, -1444.2f, 32.4f, 50f);
        public static readonly Spot Rescue = new Spot(-172.8f, -1470.5f, 31.1f, 140f);
        public static readonly Spot RescueCar = new Spot(-177.7f, -1448.0f, 31.4f, 230.5f);

        // Refugio: villa aislada en Tongva Valley
        public static readonly Spot Refuge = new Spot(-1886f, 2050f, 139.9f, 160f);
        public static readonly Spot RefugeGate = new Spot(-1900f, 2030f, 139.9f, 250f);
        public static readonly Spot RefugeDaniel = new Spot(-1889f, 2047f, 139.9f, 320f);
        public static readonly Spot RefugeMarta = new Spot(-1882f, 2046f, 139.9f, 40f);
        public static readonly Spot RefugeLaura = new Spot(-1884f, 2054f, 139.9f, 180f);
        public static readonly Spot RefugeBed = new Spot(-1878f, 2055f, 139.9f);
        public static readonly Spot RefugeCrate = new Spot(-1892f, 2053f, 139.9f);
        public static readonly Spot RefugeRadio = new Spot(-1880f, 2049f, 139.9f);
        public static readonly Spot RefugeCar = new Spot(-1894.5f, 2020.5f, 139.8f, 225f);

        // Misiones
        public static readonly Spot Market = new Spot(547f, 2671f, 41.2f, 90f);
        public static readonly Spot Sheriff = new Spot(1853f, 3688.3f, 33.3f, 210f);
        public static readonly Spot Ridge = new Spot(1020f, 2460f, 48f);
        public static readonly Spot Antenna = new Spot(752f, 1273f, 359.3f);
        public static readonly Spot Hospital = new Spot(298.6f, -584.5f, 42.3f, 70f);
        public static readonly Spot Barking = new Spot(-2555f, 2334f, 33f);
        public static readonly Spot Evacuation = new Spot(195f, -933f, 29.7f);
        public static readonly Spot Camp = new Spot(88f, 3700f, 39.7f);
        public static readonly Spot ConvoyStart = new Spot(1210f, 2690f, 36.8f, 90f);
        public static readonly Spot ConvoyEnd = new Spot(2560f, 2620f, 37f);
        public static readonly Spot ConvoyPost = new Spot(2680f, 3280f, 54.5f);
        public static readonly Spot LabApproach = new Spot(3381f, 3715f, 33.9f, 320f);
        public static readonly Spot LabGate = new Spot(3430f, 3762f, 29.4f, 260f);
        public static readonly Spot LabYard = new Spot(3540f, 3760f, 29f);
        public static readonly Spot LabDoor = new Spot(3620f, 3742f, 27.7f);
        public static readonly Spot LabOffice = new Spot(3608f, 3718f, 28.7f);
        public static readonly Spot LabWard = new Spot(3560f, 3674f, 27.1f);
        public static readonly Spot LabCell = new Spot(3532f, 3668f, 27.1f, 170f);
        public static readonly Spot LabExit = new Spot(3448f, 3700f, 29.3f, 80f);
        public static readonly Spot LabCar = new Spot(3420f, 3755f, 29.4f, 80f);
        public static readonly Spot FuelStop = new Spot(-1800f, 800f, 137f);
        public static readonly Spot Terminal = new Spot(-1037f, -2737f, 19.2f, 330f);
        public static readonly Spot Helipad = new Spot(-1112f, -2884f, 13f, 150f);
        public static readonly Spot Runway = new Spot(-1160f, -2940f, 13f);
    }
}
