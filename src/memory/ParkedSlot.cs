namespace UltimoRefugio.Memory
{
    /// <summary>Un coche de la partida tal como se escribe en coches.json.</summary>
    internal sealed class ParkedSlot
    {
        public string id { get; set; }
        public float x { get; set; }
        public float y { get; set; }
        public float z { get; set; }
        public float rumbo { get; set; }
        public string modelo { get; set; }
        /// <summary>"roto", "usado" o "intacto".</summary>
        public string estado { get; set; }
        public int gasolina { get; set; }
    }
}
