using System;
using System.IO;
using System.Linq;
using CodeWalker.GameFiles;

namespace MapPack
{
    /// <summary>Resumen de cada .ymap de una carpeta: entidades, lodDist máximo, extensiones y banderas.</summary>
    internal static class YmapInfo
    {
        public static YmapFile Read(string path)
        {
            var y = new YmapFile();
            y.Load(File.ReadAllBytes(path));
            return y;
        }

        public static int Run(string folder, int sample)
        {
            foreach (var f in Directory.GetFiles(folder, "*.ymap"))
            {
                var y = Read(f);
                var d = y.CMapData;
                var ents = y.AllEntities ?? new YmapEntityDef[0];
                Console.WriteLine($"{Path.GetFileName(f)}: name={JenkIndex.TryGetString(d.name)}({d.name}) parent={d.parent} flags={d.flags} content={d.contentFlags} " +
                    $"ents={ents.Length} grass={y.GrassInstanceBatches?.Length ?? 0} maxLod={(ents.Length == 0 ? 0 : ents.Max(e => e._CEntityDef.lodDist)):F0} " +
                    $"ext={d.entitiesExtentsMin}..{d.entitiesExtentsMax} stream={d.streamingExtentsMin}..{d.streamingExtentsMax}");
                foreach (var e in ents.Take(sample))
                {
                    var c = e._CEntityDef;
                    Console.WriteLine($"   {c.archetypeName} flags={c.flags} pos={c.position} rot={c.rotation} sc={c.scaleXY}/{c.scaleZ} parent={c.parentIndex} lod={c.lodDist}/{c.childLodDist} lvl={c.lodLevel} n={c.numChildren} prio={c.priorityLevel} ao={c.ambientOcclusionMultiplier}/{c.artificialAmbientOcclusion} tint={c.tintValue} guid={c.guid}");
                }
            }
            return 0;
        }
    }
}
