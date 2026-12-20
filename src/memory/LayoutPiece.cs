using GTA;
using GTA.Math;

namespace UltimoRefugio.Memory
{
    /// <summary>Un elemento del decorado tal como se escribe en decorado.json.</summary>
    internal sealed class LayoutPiece
    {
        public string grupo { get; set; }
        public int n { get; set; }
        public bool vehiculo { get; set; }
        public bool encendido { get; set; }
        public int modelo { get; set; }
        public float x { get; set; }
        public float y { get; set; }
        public float z { get; set; }
        public float rx { get; set; }
        public float ry { get; set; }
        public float rz { get; set; }

        // El serializador solo mira propiedades: esto no llega al archivo.
        internal Entity Live;
        internal bool Moved;
        internal Vector3 At => new Vector3(x, y, z);
        internal Vector3 Turn => new Vector3(rx, ry, rz);

        public static LayoutPiece Of(string group, int index, Entity entity) => new LayoutPiece
        {
            grupo = group,
            n = index,
            vehiculo = entity is Vehicle,
            encendido = entity is Vehicle car && car.EngineHealth > 0f,
            modelo = entity.Model.Hash,
            x = entity.Position.X, y = entity.Position.Y, z = entity.Position.Z,
            rx = entity.Rotation.X, ry = entity.Rotation.Y, rz = entity.Rotation.Z,
            Live = entity,
        };
    }
}
