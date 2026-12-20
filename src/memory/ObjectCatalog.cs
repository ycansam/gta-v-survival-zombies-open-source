using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Memory
{
    /// <summary>Lo que se sabe de un modelo de objeto, tal como se escribe en objetos.json.</summary>
    internal sealed class ObjectInfo
    {
        public int modelo { get; set; }
        public float largo { get; set; }
        public float ancho { get; set; }
        public float alto { get; set; }
        /// <summary>«si» se empuja, «no» no cede, «?» aún no se sabe: sale de contar golpes y empujes.</summary>
        public string movil { get; set; } = "?";
        public int golpes { get; set; }
        public int empujes { get; set; }
    }

    /// <summary>
    /// Catálogo de objetos del decorado: medidas y si ceden. Se mide al verlos y se corrige con lo que viven los camiones:
    /// un objeto movido por algo cuenta como empujable; uno contra el que se atasca un camión, como fijo. Las rutas
    /// (<c>Blockades</c>) y los sensores (<c>Classifier</c>) lo consultan.
    /// </summary>
    internal static class ObjectCatalog
    {
        private const int SaveMs = 10000;
        private static readonly Dictionary<int, ObjectInfo> Items = new Dictionary<int, ObjectInfo>();
        private static string _path;
        private static bool _dirty;
        private static int _saveAt;

        /// <summary>Sube cada vez que cambia lo que se sabe de un objeto que mueve las rutas.</summary>
        public static int Version { get; private set; }

        public static void Start(string path)
        {
            _path = path;
            Items.Clear();
            foreach (var info in WorldFile.Read<ObjectInfo>(path, 0) ?? new List<ObjectInfo>()) Items[info.modelo] = info;
        }

        public static ObjectInfo Get(int model) => Items.TryGetValue(model, out var info) ? info : null;

        /// <summary>Mide un objeto vivo la primera vez que se ve su modelo.</summary>
        public static void Observe(Entity entity)
        {
            int model = entity.Model.Hash;
            if (_path == null || Items.ContainsKey(model)) return;
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, model, min, max);
            var size = max.GetResult<Vector3>() - min.GetResult<Vector3>();
            Items[model] = new ObjectInfo { modelo = model, ancho = size.X, largo = size.Y, alto = size.Z };
            _dirty = true;
        }

        /// <summary>Algo lo ha movido: se puede empujar.</summary>
        public static void Pushed(int model) => Count(model, 0, 1);

        /// <summary>Un camión se ha atascado contra él.</summary>
        public static void Blocked(int model) => Count(model, 1, 0);

        private static void Count(int model, int blocked, int pushed)
        {
            if (!Items.TryGetValue(model, out var info)) return;
            string before = info.movil;
            info.golpes += blocked;
            info.empujes += pushed;
            info.movil = info.golpes > info.empujes ? "no" : info.empujes > 0 ? "si" : "?";
            _dirty = true;
            if (before != info.movil) Version++;
        }

        /// <summary>Lo que cuesta de rodeo (metros) y lo que se aparta de su centro (alcance) en la ruta.</summary>
        public static void Weigh(int model, float defaultMeters, float defaultReach, out float meters, out float reach)
        {
            var info = Get(model);
            meters = defaultMeters;
            reach = defaultReach;
            if (info == null) return;
            if (info.movil == "si") meters = 5f;
            else reach = System.Math.Max(defaultReach, System.Math.Max(info.largo, info.ancho) / 2f + 4f);
        }

        /// <summary>Guarda de vez en cuando lo aprendido.</summary>
        public static void Flush()
        {
            if (!_dirty || _path == null || Game.GameTime < _saveAt) return;
            _saveAt = Game.GameTime + SaveMs;
            _dirty = false;
            WorldFile.Write(_path, 0, Items.Values.OrderBy(i => i.modelo));
        }
    }
}
