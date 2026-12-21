using UltimoRefugio.Camps;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>Qué lleva a la vista el remolque.</summary>
    internal enum Load { Closed, People, Crates }

    internal sealed class Cargo
    {
        public Cargo(string name, string truck, string trailer, BlipColor color, Load load = Load.Closed, Stall? stall = null)
        {
            Stall = stall;
            Name = name;
            Truck = truck;
            Trailer = trailer;
            Color = color;
            Load = load;
        }

        public string Name { get; }
        public string Truck { get; }
        public string Trailer { get; }
        public BlipColor Color { get; }
        public Load Load { get; }

        /// <summary>Tipo de puesto con el que se comercia al parar; nulo, no vende.</summary>
        public Stall? Stall { get; }
    }

    /// <summary>Transportes: cuántos, qué llevan y por dónde van. Coordenadas aproximadas de carretera.</summary>
    internal static class ConvoySettings
    {
        public const int Count = 4, ReplaceMs = 1200000, StopMs = 40000, Stock = 6, ArriveMs = 10000;
        // Con cuerpo a menos de ShowAt; más allá de HideAt vuelven a ser un punto en la ruta.
        public const float ShowAt = 260f, HideAt = 300f, Speed = 16f, VirtualSpeed = 15f, ArriveRadius = 45f;
        public const float EscortRange = 175f;
        /// <summary>Distancia al jugador dentro de la cual el camión aparece en el minimapa (en depuración, siempre).</summary>
        public const float MapRadius = 400f;
        public const string Escort = "insurgent", Trucker = "s_m_m_trucker_01", Soldier = "s_m_y_swat_01",
            Refugee = "a_m_m_farmer_01";

        public static readonly Cargo[] Cargos =
        {
            new Cargo("Refugiados", "phantom", "trflat", BlipColor.White, Load.People),
            new Cargo("Armas y munición", "hauler", "armytrailer", BlipColor.Orange, Load.Crates, Stall.Armas),
            new Cargo("Comida", "packer", "trailers3", BlipColor.Green, Load.Closed, Stall.Comida),
            new Cargo("Mercancías", "phantom", "trailers2", BlipColor.Yellow, Load.Closed, Stall.Trueque),
            new Cargo("Combustible", "phantom", "tanker", BlipColor.Red, Load.Closed, Stall.Chatarra),
            new Cargo("Madera", "packer", "trailerlogs", BlipColor.Purple, Load.Closed, Stall.Chatarra),
        };

        // Se recorren de ida y vuelta.
        public static readonly Vector3[][] Routes =
        {
            // Costa oeste y norte
            new[] { V(-2180, -350, 13), V(-3050, 620, 7), V(-2600, 2300, 25), V(-2200, 4300, 48), V(-440, 5900, 33), V(1700, 6400, 32) },
            // Vuelta por Grapeseed y el desierto
            new[] { V(1700, 6400, 32), V(2500, 5100, 45), V(2900, 4350, 50), V(2700, 3300, 55), V(2050, 3000, 45), V(1600, 3215, 41) },
            // De la ciudad al desierto
            new[] { V(-75, -820, 36), V(1200, -1150, 38), V(2540, 380, 108), V(2550, 1600, 30), V(2050, 3000, 45), V(1390, 3610, 35) },
            // Del puerto a Zancudo por las colinas
            new[] { V(500, -3000, 6), V(-250, -2000, 30), V(-1150, -520, 33), V(-1890, 790, 139), V(-2600, 2300, 25), V(-1590, 2795, 17) },
        };

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    }
}
