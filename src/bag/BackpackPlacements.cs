using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA.Math;

namespace UltimoRefugio.Bag
{
    /// <summary>Dónde va cada modelo de mochila en la espalda. Se ajusta en caliente con mochilas.txt.</summary>
    internal sealed class BackpackPlacements
    {
        public struct Placement
        {
            public int Bone;
            public Vector3 Offset;
            public Vector3 Rotation;
        }

        public struct Look
        {
            public int Drawable;
            public int Texture;
        }

        private const int CheckMs = 1000;

        // Sin esta línea el archivo es del formato anterior y se regenera (queda copia en .viejo).
        private const string Marker = "# version 2";

        // Ejes de SKEL_Spine3: x sube por la columna, y va hacia el pecho (negativo = espalda), z al costado.
        private const string Defaults =
            Marker + "\n" +
            "# Se relee solo al guardar. Fila 'nombre@mujer' = solo personajes femeninos.\n" +
            "# PERSONAJE PROPIO: la mochila es una prenda (componente 5), se ajusta sola al cuerpo.\n" +
            "# ropa;mochila;drawable;textura   (drawable -1 = usar el objeto de abajo)\n" +
            "ropa;bag_small;1;0\n" +
            "ropa;bag_medium;21;0\n" +
            "ropa;bag_large;31;0\n" +
            "# PERSONAJES DE LA HISTORIA: objeto enganchado.  modelo;hueso;x;y;z;rx;ry;rz  (metros y grados)\n" +
            "# x = arriba(+)/abajo(-)   y = hacia la espalda cuanto mas negativo   z = lados\n" +
            "# hueso 24818 = SKEL_Spine3.\n" +
            "prop_michael_backpack;24818;0.046;-0.17;-0.04;0;90;180\n" +
            "p_ld_heist_bag_01;24818;0.02;0.03;0.0;0;90;180\n" +
            "prop_cs_shopping_bag;24818;-0.20;-0.18;0.0;0;90;180\n";

        private readonly string _file;
        private readonly Dictionary<string, Placement> _defaults = new Dictionary<string, Placement>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Placement> _custom = new Dictionary<string, Placement>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Look> _looks = new Dictionary<string, Look>(StringComparer.OrdinalIgnoreCase);
        private DateTime _stamp;
        private int _nextCheck;

        public BackpackPlacements(string folder)
        {
            _file = Path.Combine(folder, "mochilas.txt");
            Parse(Defaults.Split('\n'), _defaults, _looks);
            Reload();
        }

        /// <summary>Sube cada vez que se relee el archivo.</summary>
        public int Version { get; private set; }

        public void Poll(int now)
        {
            if (now < _nextCheck) return;
            _nextCheck = now + CheckMs;
            Reload();
        }

        public Placement Get(string model, bool female)
        {
            Placement p;
            if (female && (_custom.TryGetValue(model + "@mujer", out p) || !_custom.ContainsKey(model) && _defaults.TryGetValue(model + "@mujer", out p)))
                return p;
            return _custom.TryGetValue(model, out p) ? p : _defaults[model];
        }

        /// <summary>Prenda de la mochila en el personaje propio; drawable -1 si no tiene.</summary>
        public Look Clothing(string bag, bool female)
        {
            Look look;
            if (female && _looks.TryGetValue(bag + "@mujer", out look)) return look;
            return _looks.TryGetValue(bag, out look) ? look : new Look { Drawable = -1 };
        }

        private void Reload()
        {
            try
            {
                if (!File.Exists(_file)) File.WriteAllText(_file, Defaults);
                var stamp = File.GetLastWriteTimeUtc(_file);
                if (stamp == _stamp) return;
                var lines = File.ReadAllLines(_file);
                if (Array.IndexOf(lines, Marker) < 0)
                {
                    File.Copy(_file, _file + ".viejo", true);
                    File.WriteAllText(_file, Defaults);
                    lines = File.ReadAllLines(_file);
                    stamp = File.GetLastWriteTimeUtc(_file);
                }
                _custom.Clear();
                _looks.Clear();
                Parse(Defaults.Split('\n'), _defaults, _looks);
                Parse(lines, _custom, _looks);
                _stamp = stamp;
                Version++;
            }
            // Archivo abierto por el editor o carpeta sin permiso: se reintenta en la siguiente vuelta.
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static void Parse(IEnumerable<string> lines, IDictionary<string, Placement> into, IDictionary<string, Look> looks)
        {
            foreach (var line in lines)
            {
                var f = line.Trim().Split(';');
                if (f.Length == 4 && f[0] == "ropa" && int.TryParse(f[2].Trim(), out int drawable) && int.TryParse(f[3].Trim(), out int texture))
                    looks[f[1].Trim()] = new Look { Drawable = drawable, Texture = texture };
                if (f.Length < 8 || f[0].StartsWith("#")) continue;
                var n = new float[6];
                bool ok = int.TryParse(f[1].Trim(), out int bone);
                for (int i = 0; i < 6 && ok; i++)
                    ok = float.TryParse(f[i + 2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out n[i]);
                if (ok) into[f[0].Trim()] = new Placement { Bone = bone, Offset = new Vector3(n[0], n[1], n[2]), Rotation = new Vector3(n[3], n[4], n[5]) };
            }
        }
    }
}
