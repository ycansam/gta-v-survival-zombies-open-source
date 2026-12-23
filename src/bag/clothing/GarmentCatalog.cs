using System.Collections.Generic;
using System.IO;

namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>
    /// Nombres REALES (en inglés) de la ropa de los personajes propios (mp_m/f_freemode_01) por hueco, drawable y textura.
    /// Fuente: data/ropa/ropa.csv (generado por tools/ropa.py desde root-cause/v-clothingnames). Filas: g,k,slot,drawable,texture,nombre.
    /// </summary>
    internal static class GarmentCatalog
    {
        private const int AnyTexture = 0xFFFFF;

        /// <summary>Ruta de ropa.csv; la fija el arranque (carpeta de datos del mod).</summary>
        public static string File;

        private static Dictionary<long, string> _names;

        private static long Key(bool female, bool prop, int slot, int drawable, int texture) =>
            ((((female ? 1L : 0L) * 2 + (prop ? 1L : 0L)) * 16 + slot) << 40) | ((long)drawable << 20) | (long)texture;

        /// <summary>Nombre real de la prenda; nulo si no está en el catálogo (con otra textura del mismo modelo vale).</summary>
        public static string Find(bool female, bool prop, int slot, int drawable, int texture)
        {
            Load();
            string name;
            if (_names.TryGetValue(Key(female, prop, slot, drawable, texture), out name)) return name;
            return _names.TryGetValue(Key(female, prop, slot, drawable, AnyTexture), out name) ? name : null;
        }

        /// <summary>Todas las prendas con textura concreta de un hueco.</summary>
        public static IEnumerable<(int Drawable, int Texture, string Name)> Enumerate(bool female, bool prop, int slot)
        {
            Load();
            long prefix = Key(female, prop, slot, 0, 0) >> 40;
            foreach (var pair in _names)
            {
                int texture = (int)(pair.Key & 0xFFFFF);
                if (pair.Key >> 40 == prefix && texture != AnyTexture)
                    yield return ((int)((pair.Key >> 20) & 0xFFFFF), texture, pair.Value);
            }
        }

        private static void Load()
        {
            if (_names != null) return;
            var names = new Dictionary<long, string>(32768);
            string path = File;
            if (path != null && System.IO.File.Exists(path))
            {
                foreach (var line in System.IO.File.ReadLines(path))
                {
                    var p = line.Split(new[] { ',' }, 6);
                    int slot, drawable, texture;
                    if (p.Length < 6 || !int.TryParse(p[2], out slot) || !int.TryParse(p[3], out drawable) || !int.TryParse(p[4], out texture)) continue;
                    bool female = p[0] == "f", prop = p[1] == "p";
                    names[Key(female, prop, slot, drawable, texture)] = p[5];
                    long any = Key(female, prop, slot, drawable, AnyTexture);
                    if (!names.ContainsKey(any)) names[any] = p[5];
                }
            }
            _names = names;
        }
    }
}
