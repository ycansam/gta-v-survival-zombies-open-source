namespace UltimoRefugio.Items
{
    /// <summary>Un objeto concreto con su cantidad y, si es un arma, su munición y accesorios.</summary>
    internal sealed class ItemStack
    {
        public ItemStack(ItemDef def, int count = 1)
        {
            Def = def;
            Count = count;
        }

        public ItemDef Def { get; }
        public int Count { get; set; }
        /// <summary>Munición cargada (armas) o carga restante (bidón).</summary>
        public int Charge { get; set; }
        /// <summary>Ids de accesorios montados, separados por «+»; vacío si no hay.</summary>
        public string Attachments { get; set; } = "";

        /// <summary>Estado de conservación; ver <see cref="ItemCondition"/>.</summary>
        public int Condition { get; set; } = ItemCondition.Best;

        public ItemStack With(int count) =>
            new ItemStack(Def, count) { Charge = Charge, Attachments = Attachments, Condition = Condition };

        public float TotalWeight => Def.Weight * Count;

        /// <summary>Dos montones se funden solo si son del mismo tipo y no llevan estado propio.</summary>
        public bool CanMerge(ItemStack other) =>
            other.Def == Def && Condition == other.Condition && Def.MaxStack > 1 && Charge == 0 && other.Charge == 0
            && Attachments.Length == 0 && other.Attachments.Length == 0;
    }
}
