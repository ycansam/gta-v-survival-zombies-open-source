using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Convoys;
using UltimoRefugio.Infected;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>Los camiones en el mapa solo cerca del jugador (ConvoySettings.MapRadius); en modo depuración, además todo lo que mueve el mod.</summary>
    internal sealed class DebugMap
    {
        private const float SleeperRange = 300f;
        private const int Truck = 477, MaxZombies = 120, EveryMs = 500;
        private int _next;
        private readonly Dictionary<string, Ped> _people = new Dictionary<string, Ped>();

        private readonly Dictionary<string, Blip> _blips = new Dictionary<string, Blip>();
        private readonly HashSet<string> _seen = new HashSet<string>();
        private readonly List<string> _lines = new List<string>();
        private readonly string _path;

        public DebugMap(string path)
        {
            _path = path;
            On = File.Exists(path) && File.ReadAllText(path).Trim() == "1";
        }

        public bool On { get; private set; }

        /// <summary>Líneas extra de otros sistemas (objetos, gasolineras, búnkeres…), solo en depuración.</summary>
        public System.Func<IEnumerable<string>> Extra { get; set; }

        public void Toggle()
        {
            On = !On;
            File.WriteAllText(_path, On ? "1" : "0");
            _next = 0;
            if (!On) Clear();
            UltimoRefugio.Ui.Notices.Status(On ? "Depuración: ~g~sí" : "Depuración: ~r~no");
        }

        public void Update(Ped player, IEnumerable<InfectedPed> horde, Census census, IReadOnlyList<Convoy> convoys)
        {
            // Lo que se mueve se coloca en cada llamada; el recuento completo, más espaciado.
            Follow(horde, convoys);
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EveryMs;
            _seen.Clear();
            _lines.Clear();
            _people.Clear();
            var trucks = Trucks(player, convoys);
            if (On) Everything(player, horde, census, trucks);
            foreach (var gone in _blips.Keys.Where(k => !_seen.Contains(k)).ToList()) Remove(gone);
        }

        private void Follow(IEnumerable<InfectedPed> horde, IReadOnlyList<Convoy> convoys)
        {
            for (int i = 0; i < convoys.Count; i++)
                if (_blips.TryGetValue("t" + convoys[i].Name, out var truck) && truck.Exists()) truck.Position = convoys[i].At;
            if (!On) return;
            foreach (var zombie in horde)
                if (!zombie.IsGone && zombie.Ped.Exists() && _blips.TryGetValue("z" + zombie.Ped.Handle, out var blip) && blip.Exists())
                    blip.Position = zombie.Ped.Position;
            foreach (var pair in _people)
                if (pair.Value.Exists() && _blips.TryGetValue(pair.Key, out var mark) && mark.Exists()) mark.Position = pair.Value.Position;
        }

        private List<string> Trucks(Ped player, IReadOnlyList<Convoy> convoys)
        {
            var lines = new List<string>();
            for (int i = 0; i < convoys.Count; i++)
            {
                var convoy = convoys[i];
                // Sin marcador para un camión destruido o sin camión: solo existe mientras exista el vehículo o su punto virtual.
                if (convoy.Wrecked || convoy.Body != null && (convoy.Body.Destroyed || convoy.Body.TruckGone)) continue;
                // Fuera del radio el icono se retira (no el camión); la depuración los muestra todos.
                if (!On && convoy.At.DistanceTo2D(player.Position) > Config.ConvoySettings.MapRadius) continue;
                var blip = Mark("t" + convoy.Name, convoy.At, convoy.Cargo.Color, 1f, "Camión: " + convoy.Cargo.Name);
                blip.Sprite = (BlipSprite)Truck;
                blip.Color = convoy.Cargo.Color;
                blip.Name = "Camión: " + convoy.Cargo.Name;
                blip.IsShortRange = false;
                lines.Add($"{convoy.Cargo.Name}: {convoy.At.DistanceTo(player.Position):0} m, {(convoy.Queued ? convoy.State : convoy.Body?.Status ?? convoy.State)}");
            }
            return lines;
        }

        private void Everything(Ped player, IEnumerable<InfectedPed> horde, Census census, List<string> trucks)
        {
            var zombies = new HashSet<int>();
            foreach (var zombie in horde.Where(z => !z.IsGone))
            {
                zombies.Add(zombie.Ped.Handle);
            }
            // Solo los más cercanos: cientos de iconos a la vez pesan.
            var here = player.Position;
            foreach (var zombie in horde.Where(z => !z.IsGone).OrderBy(z => z.Ped.Position.DistanceTo(here)).Take(MaxZombies))
            {
                Mark("z" + zombie.Ped.Handle, zombie.Ped.Position, BlipColor.Red, 0.45f, "Infectado");
            }
            var peds = World.GetAllPeds();
            foreach (var ped in peds.Where(p => p != player && p.IsPersistent && !p.IsDead && !zombies.Contains(p.Handle)))
                {
                    Mark("p" + ped.Handle, ped.Position, BlipColor.Blue, 0.5f, "Persona del mod");
                    _people["p" + ped.Handle] = ped;
                }

            int waiting = 0;
            foreach (var pair in census.Blocks)
            {
                int count = pair.Value.Waiting.Count;
                waiting += count;
                if (count == 0) continue;
                var middle = Census.Middle(pair.Key, player.Position.Z);
                if (middle.DistanceTo2D(player.Position) > SleeperRange) continue;
                var blip = Mark("b" + pair.Key, middle, BlipColor.Purple, 0.6f, "Infectados sin cuerpo");
                blip.NumberLabel = count;
            }

            _lines.Add($"DEPURACIÓN (U)  infectados: {zombies.Count} con cuerpo, {waiting} sin él  ·  " +
                $"personajes {peds.Length}/{World.PedCapacity}  ·  vehículos {World.GetAllVehicles().Length}");
            _lines.AddRange(trucks);
        }

        public void Draw()
        {
            if (!On) return;
            var all = Extra == null ? _lines : _lines.Concat(Extra()).ToList();
            for (int i = 0; i < all.Count; i++)
                new GTA.UI.TextElement(all[i], new PointF(10f, 10f + i * 18f), 0.3f, Color.White,
                    GTA.UI.Font.ChaletLondon, GTA.UI.Alignment.Left, true, true).Draw();
        }

        public void Clear()
        {
            foreach (var key in _blips.Keys.ToList()) Remove(key);
            _lines.Clear();
        }

        private Blip Mark(string key, Vector3 at, BlipColor color, float scale, string name)
        {
            _seen.Add(key);
            if (_blips.TryGetValue(key, out var blip) && blip.Exists())
            {
                blip.Position = at;
                return blip;
            }
            blip = World.CreateBlip(at);
            blip.Color = color;
            blip.Scale = scale;
            blip.Name = name;
            blip.IsShortRange = true;
            return _blips[key] = blip;
        }

        private void Remove(string key)
        {
            if (_blips[key].Exists()) _blips[key].Delete();
            _blips.Remove(key);
        }
    }
}
