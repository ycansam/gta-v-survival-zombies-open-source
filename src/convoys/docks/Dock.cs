using GTA.Math;

namespace UltimoRefugio.Convoys
{
    /// <summary>Un muelle de carga tal como se guarda en muelles.json: parada orientada, con su entrada y su salida.</summary>
    internal sealed class Dock
    {
        public string id { get; set; }
        public int ruta { get; set; }
        public int extremo { get; set; }
        public int rango { get; set; }
        /// <summary>Id del sitio (asentamiento o parada) al que pertenece el muelle: cada sitio tiene uno solo visible.</summary>
        public string sitio { get; set; }
        /// <summary>Centro del camión parado.</summary>
        public float x { get; set; }
        public float y { get; set; }
        public float z { get; set; }
        /// <summary>Grados, convención del juego.</summary>
        public float rumbo { get; set; }
        /// <summary>Punto de aproximación, antes de la parada.</summary>
        public float ax { get; set; }
        public float ay { get; set; }
        /// <summary>Punto de salida, después de la parada.</summary>
        public float ox { get; set; }
        public float oy { get; set; }
        public float llegada { get; set; }
        public float salida { get; set; }
        /// <summary>"ok" o "invalido".</summary>
        public string estado { get; set; } = "ok";
        public string motivo { get; set; }
        /// <summary>Firma de lo que había alrededor cuando se validó.</summary>
        public string firma { get; set; }
        /// <summary>Encontrado con el criterio relajado (el extremo no tenía un tramo recto cerca).</summary>
        public bool relajado { get; set; }
        /// <summary>Índices de DockLayout.Marks que no caben (bloqueados); nulo = sin validar.</summary>
        public System.Collections.Generic.List<int> omitidas { get; set; }

        /// <summary>Muelle de un asentamiento sin ruta de camiones (ruta −1): solo decorado, guardias y luz.</summary>
        internal bool Site => ruta < 0;

        /// <summary>El muelle de cada sitio: el primero libre de cada extremo de ruta, y el único de cada asentamiento.</summary>
        internal static System.Collections.Generic.List<Dock> Principal(System.Collections.Generic.IEnumerable<Dock> docks) =>
            System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(
                System.Linq.Enumerable.GroupBy(System.Linq.Enumerable.Where(docks, d => d.estado == "ok"), d => d.sitio),
                g => System.Linq.Enumerable.First(System.Linq.Enumerable.OrderBy(g, d => d.rango))));

        /// <summary>Ruta por defecto de entrada (últimos 130 m de la llegada validada) y de salida (primeros 130 m), como x,y,z seguidos.</summary>
        public System.Collections.Generic.List<float> entrada { get; set; }
        public System.Collections.Generic.List<float> salida_ruta { get; set; }

        internal System.Collections.Generic.List<Vector3> EntryLane => Lane(entrada);
        internal System.Collections.Generic.List<Vector3> ExitLane => Lane(salida_ruta);

        private static System.Collections.Generic.List<Vector3> Lane(System.Collections.Generic.List<float> flat)
        {
            var list = new System.Collections.Generic.List<Vector3>();
            if (flat != null) for (int i = 0; i + 2 < flat.Count; i += 3) list.Add(new Vector3(flat[i], flat[i + 1], flat[i + 2]));
            return list;
        }

        internal Vector3 Stop => new Vector3(x, y, z);

        internal Vector3 Forward
        {
            get
            {
                double angle = rumbo * System.Math.PI / 180.0;
                return new Vector3((float)-System.Math.Sin(angle), (float)System.Math.Cos(angle), 0f);
            }
        }
    }
}
