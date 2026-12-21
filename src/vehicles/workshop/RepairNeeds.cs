using System;
using System.Collections.Generic;
using GTA;

namespace UltimoRefugio.Vehicles
{
    internal enum RepairLevel { None, Light, Medium, Heavy }

    /// <summary>Una pieza necesaria para reparar; <see cref="Spent"/> es falso para la caja de herramientas.</summary>
    internal sealed class RepairPart
    {
        public RepairPart(string id, int count, bool spent = true)
        {
            Id = id;
            Count = count;
            Spent = spent;
        }

        public string Id { get; }
        public int Count { get; }
        public bool Spent { get; }
    }

    /// <summary>Qué hace falta y cuánto se tarda en reparar un motor (lógica pura, sin el juego).</summary>
    internal sealed class RepairNeeds
    {
        public const float GoodHealth = 900f, MediumFloor = 650f, HeavyCeiling = 300f;

        private RepairNeeds(RepairLevel level, int seconds, List<RepairPart> parts)
        {
            Level = level;
            Seconds = seconds;
            Parts = parts;
        }

        public RepairLevel Level { get; }
        public int Seconds { get; }
        public IReadOnlyList<RepairPart> Parts { get; }

        public string LevelName => Level == RepairLevel.Light ? "Leve" : Level == RepairLevel.Medium ? "Media" : "Grave";

        /// <param name="engineHealth">Vida del motor, de 0 a 1000 (se acota).</param>
        /// <param name="driveable">Falso si el vehículo ya no arranca: cuenta como avería grave.</param>
        public static RepairNeeds For(float engineHealth, bool driveable, VehicleClass type)
        {
            float health = Math.Max(0f, Math.Min(1000f, engineHealth));
            if (health >= GoodHealth && driveable) return new RepairNeeds(RepairLevel.None, 0, new List<RepairPart>());
            RepairLevel level = !driveable || health < HeavyCeiling ? RepairLevel.Heavy
                : health < MediumFloor ? RepairLevel.Medium : RepairLevel.Light;
            float amount = AmountFactor(type), time = TimeFactor(type);
            var parts = new List<RepairPart>();
            // Solo piezas genéricas fáciles de hallar al investigar coches. Hueco para «extras» futuros
            // (puertas, ruedas, etc.): añadirlos aquí como piezas opcionales, nunca como requisito básico.
            switch (level)
            {
                case RepairLevel.Light:
                    parts.Add(Scaled("scrap", 2, amount));
                    break;
                case RepairLevel.Medium:
                    parts.Add(Scaled("scrap", 3, amount));
                    parts.Add(Scaled("car_parts", 1, amount));
                    break;
                default:
                    parts.Add(Scaled("scrap", 4, amount));
                    parts.Add(Scaled("car_parts", 2, amount));
                    parts.Add(Scaled("engine_part", 1, amount));
                    break;
            }
            parts.Add(new RepairPart("tools", 1, false));
            int baseSeconds = level == RepairLevel.Light ? 6 : level == RepairLevel.Medium ? 10 : 15;
            return new RepairNeeds(level, (int)Math.Ceiling(baseSeconds * time - 1e-4f), parts);
        }

        private static RepairPart Scaled(string id, int count, float factor) =>
            new RepairPart(id, Math.Max(1, (int)Math.Ceiling(count * factor - 1e-4f)));

        private static float AmountFactor(VehicleClass type)
        {
            if (type == VehicleClass.Motorcycles || type == VehicleClass.Cycles) return 0.5f;
            return SizeFactor(type);
        }

        private static float TimeFactor(VehicleClass type)
        {
            if (type == VehicleClass.Motorcycles || type == VehicleClass.Cycles) return 0.7f;
            return SizeFactor(type);
        }

        private static float SizeFactor(VehicleClass type)
        {
            switch (type)
            {
                case VehicleClass.Vans:
                case VehicleClass.SUVs:
                case VehicleClass.OffRoad: return 1.25f;
                case VehicleClass.Commercial:
                case VehicleClass.Industrial:
                case VehicleClass.Military: return 1.5f;
                default: return 1f;
            }
        }
    }
}
