using System;
using System.Collections.Generic;
using System.Linq;
using CodeWalker.GameFiles;
using SharpDX;

namespace MapPack
{
    internal sealed class CellInfo
    {
        public string Name;
        public int Entities;
        public float MaxLod;
        public int Cx, Cy; // centro de la celda en metros
        public byte[] Data;
    }

    /// <summary>Crea .ymap con entidades estáticas, extents ajustados y troceado en celdas.</summary>
    internal static class YmapWriter
    {
        public const float CellSize = 200f;
        private const float Pad = 10f;   // radio supuesto de un objeto; no se leen los modelos del juego

        public static CEntityDef Entity(uint hash, Vector3 pos, Quaternion worldRot, float lod)
        {
            // En el archivo la rotación va conjugada respecto al cuaternión del juego (comprobado con Vine_World).
            return new CEntityDef
            {
                archetypeName = new MetaHash(hash), flags = 32, position = pos,
                rotation = new Vector4(-worldRot.X, -worldRot.Y, -worldRot.Z, worldRot.W),
                scaleXY = 1f, scaleZ = 1f, parentIndex = -1, lodDist = lod, childLodDist = lod,
                lodLevel = rage__eLodType.LODTYPES_DEPTH_HD, priorityLevel = rage__ePriorityLevel.PRI_REQUIRED,
                ambientOcclusionMultiplier = 255, artificialAmbientOcclusion = 255,
            };
        }

        private const int MaxPerCell = 400;

        /// <summary>Celdas de 200 m; si una pasa de 400 entidades se parte en cuadrículas más finas (mínimo 50 m).</summary>
        public static List<CellInfo> Cells(string prefix, IList<CEntityDef> ents)
        {
            var parts = new List<Tuple<float, float, List<CEntityDef>>>();
            Split(ents, CellSize, parts);
            parts = parts.OrderBy(p => p.Item1).ThenBy(p => p.Item2).ToList();
            var res = new List<CellInfo>();
            for (int i = 0; i < parts.Count; i++)
            {
                string name = $"{prefix}_{i:00}";
                var g = parts[i].Item3;
                res.Add(new CellInfo { Name = name, Cx = (int)parts[i].Item1, Cy = (int)parts[i].Item2, Entities = g.Count, MaxLod = g.Max(e => e.lodDist), Data = Build(name, g) });
            }
            return res;
        }

        private static void Split(IList<CEntityDef> ents, float size, List<Tuple<float, float, List<CEntityDef>>> output)
        {
            foreach (var g in ents.GroupBy(e => new Tuple<int, int>((int)Math.Floor(e.position.X / size), (int)Math.Floor(e.position.Y / size))))
            {
                var list = g.ToList();
                if (list.Count > MaxPerCell && size > 50f) Split(list, size / 2f, output);
                else output.Add(Tuple.Create((g.Key.Item1 + 0.5f) * size, (g.Key.Item2 + 0.5f) * size, list));
            }
        }

        public static byte[] Build(string name, IList<CEntityDef> ents)
        {
            var ymap = new YmapFile { Name = name + ".ymap" };
            var d = new CMapData { name = new MetaHash(JenkHash.GenHash(name)), contentFlags = 65 };
            var emin = new Vector3(float.MaxValue); var emax = new Vector3(float.MinValue);
            float lod = 0;
            for (int i = 0; i < ents.Count; i++)
            {
                var c = ents[i];
                emin = Vector3.Min(emin, c.position - Pad); emax = Vector3.Max(emax, c.position + Pad);
                lod = Math.Max(lod, c.lodDist);
                var def = c;
                ymap.AddEntity(new YmapEntityDef(ymap, i, ref def));
            }
            d.entitiesExtentsMin = emin; d.entitiesExtentsMax = emax;
            d.streamingExtentsMin = emin - lod; d.streamingExtentsMax = emax + lod;
            ymap.CMapData = d;
            return ymap.Save();
        }

        public static YmapFile Read(byte[] data)
        {
            var y = new YmapFile();
            y.Load(data);
            return y;
        }
    }
}
