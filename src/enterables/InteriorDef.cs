using GTA.Math;

namespace UltimoRefugio.Enterables
{
    /// <summary>Un interior del catálogo (data/interiores/interiores.csv): sus IPL y dónde cae dentro.</summary>
    internal sealed class InteriorDef
    {
        public string Id, Name, Type, Origin;
        public string[] Ipls = new string[0];
        public Vector3 Center;
        /// <summary>Puerta propia en el mundo (z a NaN si hay que sacarla del suelo); nula si solo sirve de interior prestado.</summary>
        public Vector3? Door;
        /// <summary>Punto de aterrizaje conocido dentro; se prueba antes que los suelos de habitación.</summary>
        public Vector3? Landing;
        public bool Playable;
        /// <summary>El juego ya deja entrar andando por su puerta: el mod no avisa ni teletransporta.</summary>
        public bool Direct;

        /// <summary>Viviendas, garajes, oficinas y almacenes pueden ser refugio.</summary>
        public bool CanBeRefuge => Type == "vivienda" || Type == "garaje" || Type == "oficina" || Type == "almacen";
    }
}
