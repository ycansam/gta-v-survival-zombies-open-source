namespace UltimoRefugio.Resources
{
    /// <summary>Existencias de la comunidad.</summary>
    internal sealed class Inventory
    {
        public int Food { get; set; } = 3;
        public int Medicine { get; set; } = 2;
        public int Materials { get; set; }
        public int Water { get; set; } = 3;
        public int Fuel { get; set; } = 1;

        public bool TakeWater()
        {
            if (Water <= 0) return false;
            Water--;
            return true;
        }

        public bool TakeFuel()
        {
            if (Fuel <= 0) return false;
            Fuel--;
            return true;
        }

        public bool TakeFood()
        {
            if (Food <= 0) return false;
            Food--;
            return true;
        }

        public bool TakeMedicine()
        {
            if (Medicine <= 0) return false;
            Medicine--;
            return true;
        }

        public bool TakeMaterials(int amount)
        {
            if (Materials < amount) return false;
            Materials -= amount;
            return true;
        }

        public override string ToString() =>
            $"Comida {Food}   Medicinas {Medicine}   Materiales {Materials}   Agua {Water}   Garrafas {Fuel}";
    }
}
