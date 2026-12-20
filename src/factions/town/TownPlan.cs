using System;
using System.Collections.Generic;
using GTA.Math;

namespace UltimoRefugio.Rivals.Settlement
{
    internal enum Quarter { Muralla, Calle, Mando, Chabolas, Tiendas, Huerta, Oficios }

    /// <summary>Un edificio en su solar; +X mira a la entrada de la fortaleza.</summary>
    internal sealed class Lot
    {
        public Blueprint Plan;
        public float X, Y, Heading;
        public Quarter Quarter;
    }

    /// <summary>El plano: muralla interior, calle mayor desde la entrada, mando al fondo y barrios a los lados.</summary>
    internal static class TownPlan
    {
        public const float Bound = 50f, WallBound = 57.5f;
        private const float PlazaRadius = 15f;

        public static readonly (Quarter Q, float X, float Y, float Radius, float Leash, int Neighbours)[] Lives =
        {
            (Quarter.Chabolas, -22f, 26f, 10f, 15f, 6),
            (Quarter.Tiendas, 27f, 27f, 8f, 13f, 4),
        };

        // Calle mayor, paseo del mando y los dos callejones.
        private static readonly Footprint[] Streets =
        {
            Footprint.Box(new Vector2(31.5f, 2.4f), 16f, 4f, 0f),
            Footprint.Box(new Vector2(-24.5f, 2.4f), 9f, 3.5f, 0f),
            Footprint.Box(new Vector2(14f, -29f), 2.5f, 19f, 0f),
            Footprint.Box(new Vector2(-4f, 29f), 2.5f, 19f, 0f),
        };

        public static bool Reserved(Footprint shape, Vector2 market)
        {
            foreach (var street in Streets)
                if (shape.Overlaps(street, 0f)) return true;
            return shape.Touches(market, PlazaRadius);
        }

        /// <summary>Giro para que la fachada mire a un punto.</summary>
        private static float Facing(float x, float y, float toX, float toY) =>
            (float)(Math.Atan2(-(toX - x), toY - y) * 180.0 / Math.PI);

        public static IReadOnlyList<Lot> For(bool army)
        {
            var kit = army ? GuardiaKit.Make() : LibresKit.Make();
            var lots = new List<Lot>();
            void At(Quarter quarter, Blueprint plan, float x, float y, float heading) =>
                lots.Add(new Lot { Plan = plan, X = x, Y = y, Heading = heading, Quarter = quarter });
            void Home(Blueprint plan, float x, float y) => At(Quarter.Chabolas, plan, x, y, Facing(x, y, -22f, 26f));
            void Camp(Blueprint plan, float x, float y) => At(Quarter.Tiendas, plan, x, y, Facing(x, y, 27f, 27f));

            // La muralla primero, para que se quede con su sitio.
            At(Quarter.Muralla, kit.Gate(), 55f, 2.4f, 0f);
            At(Quarter.Muralla, kit.Bastion(true), 50.5f, -12f, 90f);
            At(Quarter.Muralla, kit.Bastion(true), 50.5f, 17f, 90f);
            At(Quarter.Muralla, kit.Bastion(true), -50.5f, 2.4f, -90f);
            At(Quarter.Muralla, kit.Bastion(false), 6f, -50.5f, 0f);
            At(Quarter.Muralla, kit.Bastion(false), 6f, 50.5f, 180f);
            At(Quarter.Muralla, kit.Stretch(true), -16f, -50f, 0f);
            At(Quarter.Muralla, kit.Stretch(false), -16f, 50f, 180f);
            At(Quarter.Muralla, kit.Stretch(true), 24f, -49f, 0f);
            At(Quarter.Muralla, kit.Stretch(false), 24f, 49f, 180f);

            At(Quarter.Mando, QuarterBlueprints.Mando(army), -40f, 2.4f, -90f);

            At(Quarter.Calle, StandBlueprints.Hamburguesas(), 20f, 11.5f, 180f);
            At(Quarter.Calle, StandBlueprints.Fideos(), 27f, 11.5f, 180f);
            At(Quarter.Calle, StandBlueprints.Bar(), 34f, 11.5f, 180f);
            At(Quarter.Calle, StandBlueprints.Perritos(), 41f, 11.5f, 180f);
            At(Quarter.Calle, StandBlueprints.Fruteria(), 20f, -6.5f, 0f);
            At(Quarter.Calle, StandBlueprints.Parrilla(), 27f, -6.5f, 0f);
            At(Quarter.Calle, StandBlueprints.Cartones(), 34f, -6.5f, 0f);
            At(Quarter.Calle, StandBlueprints.Pozo(), 41f, -6.5f, 0f);
            At(Quarter.Calle, kit.Booth(), 45.5f, -13f, 0f);
            At(Quarter.Calle, kit.Garland(), 23.5f, 2.4f, 0f);
            At(Quarter.Calle, kit.Garland(), 37.5f, 2.4f, 0f);
            if (!army) At(Quarter.Calle, kit.Garland(), 30.5f, 2.4f, 0f);
            At(Quarter.Calle, kit.Lamp(), 16.5f, 9f, 180f);
            At(Quarter.Calle, kit.Lamp(), 45.5f, 9f, 180f);
            At(Quarter.Calle, kit.Lamp(), -17f, 7.5f, 180f);
            At(Quarter.Calle, kit.Lamp(), -17f, -3f, 0f);
            if (!army)
            {
                At(Quarter.Calle, kit.Barrel(), 15.5f, -4.5f, 0f);
                At(Quarter.Calle, kit.Barrel(), -13f, 8.5f, 0f);
            }

            At(Quarter.Chabolas, QuarterBlueprints.Hoguera(!army), -22f, 26f, 0f);
            Home(kit.Tall(), -33f, 22f);
            Home(kit.Shack(), -29f, 33.5f);
            Home(kit.Shelter(), -20f, 36f);
            Home(QuarterBlueprints.ChabolaB(), -12f, 31f);
            Home(QuarterBlueprints.ChabolaC(), -12f, 19f);
            Home(kit.Shack(), -24f, 15f);
            Home(kit.Tent(), -38f, 12f);
            Home(kit.Tent(), -9f, 40f);
            At(Quarter.Chabolas, QuarterBlueprints.Letrinas(), -30f, 8.5f, 0f);

            At(Quarter.Tiendas, QuarterBlueprints.Hoguera(false), 27f, 27f, 0f);
            Camp(kit.Tent(), 19f, 21f);
            Camp(kit.Tent(), 35f, 20f);
            Camp(kit.Tent(), 36f, 30f);
            Camp(kit.Shack(), 17f, 31f);
            Camp(kit.Shelter(), 27f, 36f);

            At(Quarter.Oficios, QuarterBlueprints.Taller(kit.Boxes[0]), 23f, -19f, 0f);
            At(Quarter.Oficios, QuarterBlueprints.Armeria(army, kit.Boxes[2]), 37.5f, -18.5f, 0f);
            At(Quarter.Oficios, QuarterBlueprints.Clinica(), 25f, -33f, 0f);
            At(Quarter.Oficios, kit.Shack(), 38f, -31f, 0f);
            At(Quarter.Oficios, kit.Debris(), 8f, -20f, 0f);
            At(Quarter.Huerta, QuarterBlueprints.Huerto(), -18f, -25f, 0f);
            At(Quarter.Huerta, QuarterBlueprints.Deposito(army), -40f, -12f, -90f);
            At(Quarter.Huerta, QuarterBlueprints.Almacen(army, kit.Boxes[1]), -8f, -38f, 0f);
            At(Quarter.Huerta, kit.Tall(), -33f, -27f, 45f);
            At(Quarter.Huerta, kit.Debris(), -10f, -16f, 0f);

            // Solo la Guardia: aspecto de puesto militar; si no cabe, se omite.
            if (army)
            {
                At(Quarter.Calle, GuardiaExtras.Control(), 48f, -4.5f, 0f);
                At(Quarter.Calle, GuardiaExtras.Control(), 48f, 9f, 180f);
                At(Quarter.Oficios, GuardiaExtras.ParqueMovil(), 3f, -32f, 0f);
                At(Quarter.Oficios, GuardiaExtras.Transmisiones(), -28f, -9f, 0f);
                At(Quarter.Tiendas, GuardiaExtras.CuartelTiendas(), 6f, 25f, 180f);
                At(Quarter.Huerta, GuardiaExtras.Polvorin(), -45f, -34f, 0f);
                At(Quarter.Calle, GuardiaExtras.CocinaDeCampana(), -9f, 9f, 180f);
            }
            return lots;
        }
    }
}
