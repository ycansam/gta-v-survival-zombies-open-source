using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace UltimoRefugio.Saves
{
    /// <summary>
    /// Partidas propias en <c>scripts/UltimoRefugio/guardados/</c>: <c>slotN.save</c>, la partida activa (<c>activo.txt</c>)
    /// y qué partida es dueña del mundo vivo de <c>partida/</c> (<c>mundo.txt</c>); el de las demás espera en <c>slotN.partida/</c>.
    /// Un guardado fijo (<c>slotN.fija</c>) no se vuelve a escribir: al cargarlo se sigue jugando en una copia.
    /// </summary>
    internal sealed class SaveSlots
    {
        public const int MaxSlots = 999;
        private readonly string _scripts, _folder, _world;

        public SaveSlots(string scriptsFolder)
        {
            _scripts = scriptsFolder;
            _folder = Path.Combine(scriptsFolder, "UltimoRefugio", "guardados");
            _world = Path.Combine(scriptsFolder, "UltimoRefugio", "partida");
            Directory.CreateDirectory(_folder);
            // Una migración fallida no puede impedir que el mod arranque.
            try { Migrate(); }
            catch (Exception error) { Diagnostics.StuckLog.Trace("guardados: migración fallida: " + error.GetType().Name + " " + error.Message); }
        }

        private string FileOf(int n) => Path.Combine(_folder, "slot" + n + ".save");
        private string WorldOf(int n) => Path.Combine(_folder, "slot" + n + ".partida");
        private string LabelOf(int n) => Path.Combine(_folder, "slot" + n + ".nombre");
        private string KeptOf(int n) => Path.Combine(_folder, "slot" + n + ".fija");
        private string ActiveFile => Path.Combine(_folder, "activo.txt");
        private string OwnerFile => Path.Combine(_folder, "mundo.txt");

        /// <summary>Número de la partida activa; si no hay ninguna apuntada, la más reciente o la 1.</summary>
        public int ActiveNumber => ReadNumber(ActiveFile) is int n && n > 0 ? n : (Latest()?.Number ?? 1);

        /// <summary>Archivo donde escribe y de donde lee la partida en curso.</summary>
        public string ActivePath => FileOf(ActiveNumber);

        public bool Any => List().Count > 0;

        public SlotInfo Latest() => List().OrderByDescending(s => s.Modified).FirstOrDefault();

        public List<SlotInfo> List()
        {
            var list = new List<SlotInfo>();
            for (int n = 1; n <= MaxSlots; n++)
                if (SaveStore.Exists(FileOf(n))) list.Add(Describe(n));
            return list;
        }

        private SlotInfo Describe(int n)
        {
            Dictionary<string, string> data;
            try { data = new SaveFile(FileOf(n)).Read(); }
            catch (InvalidDataException error)
            {
                Diagnostics.StuckLog.Trace("guardados: " + error.Message);
                data = new Dictionary<string, string>();
            }
            return new SlotInfo
            {
                Number = n,
                Path = FileOf(n),
                Label = File.Exists(LabelOf(n)) ? File.ReadAllText(LabelOf(n)).Trim() : "",
                Modified = File.GetLastWriteTime(FileOf(n)),
                Kept = File.Exists(KeptOf(n)),
                Level = SaveFile.Number(data, "level", 1),
                Hour = SaveFile.Number(data, "hour", 12),
                Position = SaveFile.Point(data, "position"),
            };
        }

        /// <summary>Primer número libre; la partida no existe hasta que el mod la escribe.</summary>
        public int Create()
        {
            for (int n = 1; n <= MaxSlots; n++)
                if (!SaveStore.Exists(FileOf(n)) && !Directory.Exists(WorldOf(n))) return n;
            return MaxSlots;
        }

        /// <summary>Hace activa la partida y deja en <c>partida/</c> su mundo (el anterior se aparta, no se borra).</summary>
        public void Activate(int n)
        {
            n = Playable(n);
            int owner = ReadNumber(OwnerFile) ?? 0;
            if (owner != n)
            {
                if (Directory.Exists(_world))
                {
                    if (owner > 0) Move(_world, WorldOf(owner));
                    else Directory.Delete(_world, true);
                }
                if (Directory.Exists(WorldOf(n))) Move(WorldOf(n), _world);
                File.WriteAllText(OwnerFile, n.ToString(CultureInfo.InvariantCulture));
            }
            File.WriteAllText(ActiveFile, n.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Copia fija de la partida en curso; 0 si no se pudo.</summary>
        public int Keep()
        {
            try
            {
                int copy = Duplicate(ActiveNumber);
                if (copy > 0) File.WriteAllText(KeptOf(copy), "");
                return copy;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Diagnostics.StuckLog.Trace("guardados: sin copia fija: " + error.Message);
                return 0;
            }
        }

        // Un guardado fijo se juega sobre una copia, que pasa a ser la más reciente.
        private int Playable(int n)
        {
            if (!File.Exists(KeptOf(n))) return n;
            int copy = Duplicate(n);
            if (copy == 0) return n;
            File.SetLastWriteTime(FileOf(copy), DateTime.Now);
            return copy;
        }

        public int Duplicate(int n)
        {
            int copy = Create();
            if (!File.Exists(FileOf(n)) || copy == n || File.Exists(FileOf(copy))) return 0;
            File.Copy(FileOf(n), FileOf(copy), true);
            if (File.Exists(LabelOf(n))) File.Copy(LabelOf(n), LabelOf(copy), true);
            int owner = ReadNumber(OwnerFile) ?? 0;
            string source = owner == n || owner == 0 && ActiveNumber == n ? _world : WorldOf(n);
            if (Directory.Exists(source)) CopyTree(source, WorldOf(copy));
            return copy;
        }

        public void Delete(int n)
        {
            foreach (var path in new[] { FileOf(n), LabelOf(n), KeptOf(n) }.Concat(SaveStore.Companions.Select(s => FileOf(n) + s)))
                if (File.Exists(path)) File.Delete(path);
            if (Directory.Exists(WorldOf(n))) Directory.Delete(WorldOf(n), true);
            if ((ReadNumber(OwnerFile) ?? 0) == n)
            {
                if (Directory.Exists(_world)) Directory.Delete(_world, true);
                File.Delete(OwnerFile);
            }
            if (ReadNumber(ActiveFile) == n) File.Delete(ActiveFile);
        }

        // Una sola vez: la partida de siempre pasa al hueco 1 (se copia, el original no se toca) y los respaldos con nombre, a los siguientes.
        private void Migrate()
        {
            string done = Path.Combine(_folder, "migrado.txt");
            if (File.Exists(done)) return;
            string legacy = Path.Combine(_scripts, "UltimoRefugio.save");
            int next = 1;
            try
            {
                if (File.Exists(legacy) && !File.Exists(FileOf(1)))
                {
                    File.Copy(legacy, FileOf(1));
                    File.WriteAllText(OwnerFile, "1");
                    File.WriteAllText(ActiveFile, "1");
                }
            }
            catch (Exception error) { Diagnostics.StuckLog.Trace("guardados: no se pudo copiar la partida: " + error.Message); }
            next = 2;
            const string prefix = "UltimoRefugio.save.";
            foreach (var path in Directory.GetFiles(_scripts, prefix + "*"))
            {
                try
                {
                    string suffix = Path.GetFileName(path).Substring(prefix.Length);
                    if (suffix.EndsWith("bak") || suffix.EndsWith("tmp")) continue;
                    while (next <= MaxSlots && File.Exists(FileOf(next))) next++;
                    if (next > MaxSlots) break;
                    File.Copy(path, FileOf(next));
                    File.WriteAllText(LabelOf(next), suffix);
                    next++;
                }
                catch (Exception error) { Diagnostics.StuckLog.Trace("guardados: respaldo omitido " + Path.GetFileName(path) + ": " + error.Message); }
            }
            File.WriteAllText(done, DateTime.Now.ToString("s"));
        }

        private static int? ReadNumber(string path) =>
            File.Exists(path) && int.TryParse(File.ReadAllText(path).Trim(), out int n) ? n : (int?)null;

        private static void Move(string from, string to)
        {
            if (Directory.Exists(to)) Directory.Delete(to, true);
            Directory.Move(from, to);
        }

        private static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var file in Directory.GetFiles(from)) File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);
            foreach (var dir in Directory.GetDirectories(from)) CopyTree(dir, Path.Combine(to, Path.GetFileName(dir)));
        }
    }
}
