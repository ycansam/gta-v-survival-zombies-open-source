using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Resources;
using UltimoRefugio.Survivors;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Camps
{
    /// <summary>Los campamentos con servicios que rodean a los puestos militares.</summary>
    internal sealed class RefugeeCamps
    {
        private const float Reach = 2.5f, WorkshopReach = 5f;
        private const int CooldownMs = 600000, RepairCost = 3;

        private readonly List<RefugeeCamp> _camps = CampZones.Homes
            // Las fortalezas tienen dentro su propio mercado.
            .Concat(StrongholdSettings.All.Where(s => !s.Army).Select(s => s.Center))
            .Select(at => new RefugeeCamp(at)).ToList();
        private readonly Dictionary<(RefugeeCamp, Service), int> _readyAt = new Dictionary<(RefugeeCamp, Service), int>();
        private readonly List<Blip> _blips = new List<Blip>();
        private readonly Inventory _inventory;
        private readonly Factions _factions;
        private readonly SiteMemory _sites;

        public RefugeeCamps(Inventory inventory, Factions factions, SiteMemory sites)
        {
            _sites = sites;
            _inventory = inventory;
            Trade = new TradeMenu(inventory);
            Rest = new Rest(inventory);
            _factions = factions;
        }

        public TradeMenu Trade { get; }
        public Rest Rest { get; }

        private RefugeeCamp BedAt(Ped player) => player.IsInVehicle() || !Rest.Offered ? null
            : _camps.FirstOrDefault(c => c.Built && c.Guest.At != Vector3.Zero
                && c.Guest.At.DistanceTo2D(player.Position) < 2f);

        // A pie y delante de la mesa de un puesto.
        private (Stall Kind, Vector3 Front)? StallAt(Ped player) => player.IsInVehicle() ? null
            : _camps.Where(c => c.Built).SelectMany(c => c.StallFronts)
                .Where(s => s.Front.DistanceTo2D(player.Position) < 2f).Cast<(Stall, Vector3)?>().FirstOrDefault();

        public IEnumerable<Ped> People => _camps.SelectMany(c => c.People).Where(p => p.Exists());

        public IEnumerable<Vector3> Centers => _camps.Where(c => c.Built).Select(c => c.Center);

        /// <summary>Dónde están todos, estén montados o no.</summary>
        public IEnumerable<Vector3> Sites => _camps.Select(c => c.Center);

        /// <summary>Los refugiados, sin quienes atienden los puestos.</summary>
        public IEnumerable<Ped> Neighbours => _camps.SelectMany(c => c.Neighbours).Where(p => p.Exists());

        /// <summary>Esperas de cada servicio, como "campamento:servicio:segundos".</summary>
        public string SaveLine => "services=" + string.Join(",", _readyAt.Where(p => p.Value > Game.GameTime)
            .Select(p => $"{_camps.IndexOf(p.Key.Item1)}:{(int)p.Key.Item2}:{(p.Value - Game.GameTime) / 1000}"));

        public void Restore(IEnumerable<string> entries)
        {
            foreach (var parts in entries.Select(e => e.Split(':')))
                if (parts.Length == 3 && int.TryParse(parts[0], out int camp) && camp >= 0 && camp < _camps.Count
                    && int.TryParse(parts[1], out int service) && int.TryParse(parts[2], out int seconds))
                    _readyAt[(_camps[camp], (Service)service)] = Game.GameTime + seconds * 1000;
        }

        /// <summary>El campamento de una fortaleza que ha cambiado de sitio.</summary>
        public void Retarget(Vector3 from, Vector3 to)
        {
            int i = _camps.FindIndex(c => c.Center.DistanceTo2D(from) < 30f);
            if (i < 0) return;
            _camps[i].MoveTo(to);
            if (i < _blips.Count && _blips[i] != null && _blips[i].Exists()) _blips[i].Position = to;
        }

        public void Mark()
        {
            foreach (var camp in _camps)
            {
                var blip = World.CreateBlip(camp.Center);
                Diagnostics.Discovery.Track(blip, camp.Center);
                blip.Sprite = BlipSprite.Safehouse;
                blip.Color = BlipColor.Green;
                blip.Name = "Campamento de refugiados";
                blip.IsShortRange = true;
                _blips.Add(blip);
            }
        }

        public void Update(Ped player)
        {
            foreach (var camp in _camps)
            {
                bool near = camp.Center.DistanceTo(player.Position) < (camp.Built ? WorldSettings.SceneLoadRadius : OutpostSettings.PeopleRadius);
                if (near && !camp.Built) camp.Build(player, _factions.Survivors, _sites);
                else if (!near && camp.Built) camp.Demolish();
                camp.Animate();
            }
        }

        public string Prompt(Ped player)
        {
            if (BedAt(player) != null) return $"Pulsa ~INPUT_CONTEXT~ para dormir hasta las 7:00 ({BedSpot.Cost} materiales)";
            if (Scenario.Night.Is && (StallAt(player) != null || At(player) != null))
                // En el vehículo este aviso cede ante dormir dentro.
                return player.IsInVehicle() && Rest.Offered ? null : "Están durmiendo; vuelve por la mañana";
            if (StallAt(player) != null) return "Pulsa ~INPUT_CONTEXT~ para comerciar";
            if (!(At(player) is var (camp, service))) return null;
            if (_readyAt.TryGetValue((camp, service), out int ready) && Game.GameTime < ready) return "Aquí ya te han atendido; vuelve más tarde";
            switch (service)
            {
                case Service.Comedor: return "Pulsa ~INPUT_CONTEXT~ para pedir raciones";
                case Service.Enfermeria: return "Pulsa ~INPUT_CONTEXT~ para que te curen";
                default: return $"Pulsa ~INPUT_CONTEXT~ para reparar y repostar ({RepairCost} materiales)";
            }
        }

        /// <param name="refuel">Llena el depósito del vehículo dado.</param>
        public bool Use(Ped player, System.Action<Vehicle> refuel)
        {
            if (BedAt(player) != null)
            {
                Rest.Start(player, new BedSpot(player.Position));
                return true;
            }
            if (Scenario.Night.Is) return !(player.IsInVehicle() && Rest.Offered) && (StallAt(player) != null || At(player) != null);
            if (StallAt(player) is var (kind, front))
            {
                Trade.Open(kind, front);
                return true;
            }
            if (!(At(player) is var (camp, service))) return false;
            if (_readyAt.TryGetValue((camp, service), out int ready) && Game.GameTime < ready) return true;
            if (service == Service.Comedor)
            {
                _inventory.Food += 3;
                _inventory.Water += 3;
                UltimoRefugio.Ui.Notices.Good("Os dan comida y agua.");
            }
            else if (service == Service.Enfermeria)
            {
                player.Health = player.MaxHealth;
                player.ClearBloodDamage();
                _inventory.Medicine += 1;
                UltimoRefugio.Ui.Notices.Good("Curado. Te llevas unas vendas.");
            }
            else if (!Repair(player, refuel)) return true;
            _readyAt[(camp, service)] = Game.GameTime + CooldownMs;
            return true;
        }

        public void Clear()
        {
            Trade.Close();
            foreach (var camp in _camps) camp.Demolish();
            foreach (var blip in _blips.Where(b => b.Exists())) blip.Delete();
            _blips.Clear();
        }

        private bool Repair(Ped player, System.Action<Vehicle> refuel)
        {
            var vehicle = player.CurrentVehicle ?? World.GetClosestVehicle(player.Position, WorkshopReach);
            if (vehicle == null) UltimoRefugio.Ui.Notices.Fail("Acerca un vehículo al taller.");
            else if (!_inventory.TakeMaterials(RepairCost)) UltimoRefugio.Ui.Notices.Fail($"Hacen falta {RepairCost} materiales.");
            else
            {
                vehicle.Repair();
                refuel(vehicle);
                UltimoRefugio.Ui.Notices.Good("Vehículo reparado y con el depósito lleno.");
                return true;
            }
            return false;
        }

        private (RefugeeCamp, Service)? At(Ped player)
        {
            foreach (var camp in _camps.Where(c => c.Built))
            {
                if (camp.Station(Service.Taller).DistanceTo2D(player.Position) < WorkshopReach) return (camp, Service.Taller);
                if (player.IsInVehicle()) continue;
                foreach (var service in new[] { Service.Comedor, Service.Enfermeria })
                    if (camp.Station(service).DistanceTo2D(player.Position) < Reach) return (camp, service);
            }
            return null;
        }
    }
}
