using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// Todas las gasolineras del mapa, descubiertas por sus surtidores al pasar cerca. Cada una lleva
    /// su existencia y se rellena dos veces por día de juego (cada 12 h de reloj = 24 min reales).
    /// </summary>
    internal sealed class GasStations
    {
        public const float Capacity = 300f;
        private const float MergeRadius = 40f, ScanRadius = 70f;
        private const int ScanEveryMs = 1500;
        private const double RefillHours = 12.0;

        private static readonly string[] PumpModels =
        {
            "prop_gas_pump_1a", "prop_gas_pump_1b", "prop_gas_pump_1c", "prop_gas_pump_1d",
            "prop_gas_pump_old2", "prop_gas_pump_old3", "prop_vintage_pump",
        };

        private static readonly HashSet<int> PumpHashes = new HashSet<int>(PumpModels.Select(m => new Model(m).Hash));

        internal sealed class Station
        {
            public Vector3 Center;
            public float Stock = Capacity;
            public long Slot;
            public Blip Blip;
        }

        // Surtidores conocidos del mapa (coordenadas aproximadas): solo para depuración, antes de descubrirlos.
        private static readonly Vector3[] Known =
        {
            new Vector3(-70f, -1761f, 29f), new Vector3(265f, -1261f, 30f), new Vector3(1163f, -323f, 69f), new Vector3(-724f, -935f, 19f),
            new Vector3(-1437f, -276f, 46f), new Vector3(-2096f, -320f, 13f), new Vector3(-526f, -1211f, 18f), new Vector3(819f, -1028f, 26f),
            new Vector3(1208f, -1402f, 35f), new Vector3(620f, 269f, 103f), new Vector3(-319f, -1471f, 30f), new Vector3(1181f, 2651f, 38f),
            new Vector3(2005f, 3774f, 32f), new Vector3(2680f, 3263f, 55f), new Vector3(1701f, 4924f, 42f), new Vector3(1687f, 6416f, 32f),
            new Vector3(-93f, 6410f, 31f), new Vector3(179f, 6602f, 31f), new Vector3(-2555f, 2334f, 33f), new Vector3(2557f, 380f, 108f),
        };
        private readonly List<Blip> _knownBlips = new List<Blip>();

        /// <summary>En depuración muestra también los surtidores aún no descubiertos; al apagarla los quita.</summary>
        public void SyncDebug(bool on)
        {
            if (!on)
            {
                foreach (var blip in _knownBlips.Where(b => b != null && b.Exists())) blip.Delete();
                _knownBlips.Clear();
                return;
            }
            if (_knownBlips.Count > 0) return;
            foreach (var spot in Known.Where(k => Near(k, 120f) == null))
            {
                var blip = World.CreateBlip(spot);
                blip.Sprite = BlipSprite.JerryCan;
                blip.Color = BlipColor.Red;
                blip.Scale = 0.7f;
                blip.IsShortRange = true;
                blip.Name = "Gasolinera (sin descubrir, aprox.)";
                _knownBlips.Add(blip);
            }
        }

        private readonly List<Station> _stations = new List<Station>();
        private int _nextScan;

        public IReadOnlyList<Station> All => _stations;

        /// <summary>Medio día de juego completo desde el año 2000: cambia de valor cada 12 h de reloj.</summary>
        public static long CurrentSlot() => (long)Math.Floor((World.CurrentDate - new DateTime(2000, 1, 1)).TotalHours / RefillHours);

        public string SaveLine => "gas=" + string.Join(",", _stations.Select(s => string.Format(CultureInfo.InvariantCulture,
            "{0};{1};{2};{3};{4}", s.Center.X, s.Center.Y, s.Center.Z, (int)s.Stock, s.Slot)));

        public void Restore(IEnumerable<string> entries)
        {
            foreach (var parts in entries.Select(e => e.Split(';')))
            {
                if (parts.Length != 5
                    || !float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                    || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)
                    || !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z)
                    || !int.TryParse(parts[3], out int stock) || !long.TryParse(parts[4], out long slot)) continue;
                _stations.Add(new Station { Center = new Vector3(x, y, z), Stock = stock, Slot = slot });
            }
        }

        public void Update(Ped player)
        {
            if (Game.GameTime < _nextScan) return;
            _nextScan = Game.GameTime + ScanEveryMs;
            Discover(player);
            long slot = CurrentSlot();
            foreach (var station in _stations)
                if (station.Slot < slot)
                {
                    station.Stock = Capacity;
                    station.Slot = slot;
                }
        }

        public Station Near(Vector3 position, float radius) =>
            _stations.Where(s => s.Center.DistanceTo2D(position) < radius)
                .OrderBy(s => s.Center.DistanceTo2D(position)).FirstOrDefault();

        /// <summary>Saca hasta <paramref name="amount"/> de la existencia y devuelve lo que había.</summary>
        public float Take(Station station, float amount)
        {
            float given = Math.Min(amount, station.Stock);
            station.Stock -= given;
            return given;
        }

        /// <summary>Pone el icono de cada gasolinera descubierta (solo existen las ya vistas o guardadas).</summary>
        public void ShowBlips()
        {
            foreach (var station in _stations)
            {
                if (station.Blip != null && station.Blip.Exists()) continue;
                station.Blip = World.CreateBlip(station.Center);
                station.Blip.Sprite = BlipSprite.JerryCan;
                station.Blip.Name = "Gasolinera";
                station.Blip.IsShortRange = true;
            }
        }

        public void Clear()
        {
            foreach (var station in _stations.Where(s => s.Blip != null && s.Blip.Exists())) station.Blip.Delete();
            foreach (var station in _stations) station.Blip = null;
            SyncDebug(false);
        }

        private void Discover(Ped player)
        {
            foreach (var prop in World.GetNearbyProps(player.Position, ScanRadius))
            {
                if (!PumpHashes.Contains(prop.Model.Hash)) continue;
                var known = Near(prop.Position, MergeRadius);
                if (known != null) continue;
                var station = new Station { Center = prop.Position, Slot = CurrentSlot() };
                _stations.Add(station);
                ShowBlips();
            }
        }
    }
}
