using System;
using System.IO;
using System.Linq;
using System.Text;
using CodeWalker.GameFiles;

namespace MapPack
{
    /// <summary>Crea el dlc.rpf: setup2.xml, content.xml y un *_metadata.rpf por grupo en x64\levels\gta5 (esquema del hospital).</summary>
    internal static class Packer
    {
        public static void Pack(string game, string stagingDir, string outRpf, string pack)
        {
            GTA5Keys.LoadFromPath(game);
            string tmp = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(outRpf)), "tmp_rpf");
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
            Directory.CreateDirectory(tmp);
            if (File.Exists(outRpf)) File.Delete(outRpf);

            var groups = Directory.GetDirectories(stagingDir).OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToList();
            var names = groups.Select(g => $"apoc_{Path.GetFileName(g)}_metadata.rpf").ToList();
            for (int i = 0; i < groups.Count; i++)
            {
                string path = Path.Combine(tmp, names[i]);
                var meta = RpfFile.CreateNew(tmp, names[i]);
                foreach (var f in Directory.GetFiles(groups[i]))
                    RpfFile.CreateFile(meta.Root, Path.GetFileName(f), File.ReadAllBytes(f));
            }

            var rpf = RpfFile.CreateNew(Path.GetDirectoryName(Path.GetFullPath(outRpf)), Path.GetFullPath(outRpf));
            var xml = Encoding.UTF8;
            RpfFile.CreateFile(rpf.Root, "setup2.xml", xml.GetBytes(Setup(pack)));
            RpfFile.CreateFile(rpf.Root, "content.xml", xml.GetBytes(Content(pack, names)));
            var dir = rpf.Root;
            foreach (var part in new[] { "x64", "levels", "gta5" }) dir = RpfFile.CreateDirectory(dir, part);
            foreach (var n in names) RpfFile.CreateFile(dir, n, File.ReadAllBytes(Path.Combine(tmp, n)));
            Directory.Delete(tmp, true);
        }

        private static string Setup(string p) => $@"<?xml version=""1.0"" encoding=""utf-8""?>
<SSetupData>
	<deviceName>dlc_{p}</deviceName>
	<datFile>content.xml</datFile>
	<timeStamp>{DateTime.Now:dd/MM/yyyy HH:mm:ss}</timeStamp>
	<nameHash>{p}</nameHash>
	<contentChangeSets />
	<contentChangeSetGroups>
		<Item>
			<NameHash>GROUP_EARLY_ON</NameHash>
			<ContentChangeSets>
				<Item>CCS_{p}_NG_INIT</Item>
			</ContentChangeSets>
		</Item>
		<Item>
			<NameHash>GROUP_UPDATE_STREAMING</NameHash>
			<ContentChangeSets>
				<Item>CCS_{p}_NG_STREAMING</Item>
				<Item>CCS_{p}_NG_STREAMING_MAP</Item>
			</ContentChangeSets>
		</Item>
		<Item>
			<NameHash>GROUP_UPDATE_TEXT</NameHash>
			<ContentChangeSets>
				<Item>CCS_{p}_NG_TEXT</Item>
			</ContentChangeSets>
		</Item>
	</contentChangeSetGroups>
	<startupScript />
	<scriptCallstackSize value=""0"" />
	<type>EXTRACONTENT_LEVEL_PACK</type>
	<order value=""98"" />
	<minorOrder value=""0"" />
	<isLevelPack value=""true"" />
	<dependencyPackHash />
	<requiredVersion />
	<subPackCount value=""0"" />
</SSetupData>
";

        private static string Content(string p, System.Collections.Generic.List<string> rpfs)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<CDataFileMgr__ContentsOfDataFileXml>\n\t<disabledFiles />\n\t<includedXmlFiles />\n\t<includedDataFiles />\n\t<dataFiles>\n");
            foreach (var n in rpfs)
                sb.Append($"\t\t<Item>\n\t\t\t<filename>dlc_{p}:/%PLATFORM%/levels/gta5/{n}</filename>\n\t\t\t<fileType>RPF_FILE</fileType>\n\t\t\t<overlay value=\"false\" />\n\t\t\t<disabled value=\"false\" />\n\t\t\t<persistent value=\"false\" />\n\t\t\t<contents>CONTENTS_DLC_MAP_DATA</contents>\n\t\t</Item>\n");
            sb.Append($"\t</dataFiles>\n\t<contentChangeSets>\n\t\t<Item>\n\t\t\t<changeSetName>CCS_{p}_NG_STREAMING_MAP</changeSetName>\n\t\t\t<filesToEnable>\n");
            foreach (var n in rpfs) sb.Append($"\t\t\t\t<Item>dlc_{p}:/%PLATFORM%/levels/gta5/{n}</Item>\n");
            sb.Append("\t\t\t</filesToEnable>\n\t\t\t<executionConditions>\n\t\t\t\t<activeChangesetConditions>\n\t\t\t\t</activeChangesetConditions>\n\t\t\t\t<genericConditions>$level=MO_JIM_L11</genericConditions>\n\t\t\t</executionConditions>\n\t\t</Item>\n\t</contentChangeSets>\n\t<patchFiles />\n</CDataFileMgr__ContentsOfDataFileXml>\n");
            return sb.ToString();
        }
    }
}
