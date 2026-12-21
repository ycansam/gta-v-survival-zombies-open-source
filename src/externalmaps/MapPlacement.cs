using GTA;
using GTA.Math;

namespace UltimoRefugio.ExternalMaps
{
    /// <summary>Un objeto de un mapa externo (formato de Menyoo): su modelo, dónde va y el prop vivo si está creado.</summary>
    internal sealed class MapPlacement
    {
        public uint Hash;
        public Vector3 Position;
        public Vector3 Rotation;
        public bool Frozen = true;
        public bool Collision = true;
        public bool Bad;
        public int Tries;
        public Prop Prop;
        /// <summary>Nombre del modelo según el XML (HashName); vacío si no lo trae.</summary>
        public string Name = "";
        /// <summary>Clave estable de la colocación: archivo e índice dentro del XML.</summary>
        public string Key = "";
        /// <summary>Era un vehículo (Type 2) del XML: se usa solo como sitio de un coche de escenario.</summary>
        public bool Vehicle;
        /// <summary>El prop nace congelado y, con el suelo cargado, pasa a dinámico.</summary>
        public bool Movable;
        public bool Settled;
        /// <summary>El jugador ya se llevó lo que había aquí (el objeto o el coche): no se vuelve a crear.</summary>
        public bool Gone;

        public bool Live => Prop != null && Prop.Exists();
    }
}
