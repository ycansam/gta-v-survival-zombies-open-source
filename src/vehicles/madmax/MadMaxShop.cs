using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Refuges;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Lógica de compra del taller Mad Max: qué modelos existen en esta versión, cuánto cuestan y la entrega del coche comprado.</summary>
    internal sealed class MadMaxShop
    {
        private readonly MaterialLedger _ledger;
        private readonly Action<Vehicle> _deliver;
        private List<MadMaxEntry> _available;

        /// <param name="deliver">Hace propio el coche entregado (asignarlo, gasolina, guardar).</param>
        public MadMaxShop(MaterialLedger ledger, Action<Vehicle> deliver)
        {
            _ledger = ledger;
            _deliver = deliver;
        }

        /// <summary>Los modelos del catálogo que existen en esta versión del juego (se comprueba una vez).</summary>
        public IReadOnlyList<MadMaxEntry> Available =>
            _available ?? (_available = MadMaxCatalog.All.Where(e => new Model(e.Model).IsValid).ToList());

        public List<MaterialLine> Lines(MadMaxEntry entry) => _ledger.Check(entry.Cost);

        public bool CanPay(MadMaxEntry entry) => _ledger.CanPay(entry.Cost);

        public string NameOf(MadMaxEntry entry)
        {
            try
            {
                string name = Game.GetLocalizedString(Vehicle.GetModelDisplayName(new Model(entry.Model)));
                if (!string.IsNullOrWhiteSpace(name) && name != "NULL") return name;
            }
            catch (Exception) { }
            return entry.FallbackName;
        }

        /// <summary>Cobra y entrega el coche delante del taller. Falso (sin cobrar) si no se puede crear o faltan materiales.</summary>
        public bool Buy(MadMaxEntry entry, Vector3 at, float heading)
        {
            if (!CanPay(entry)) { UltimoRefugio.Ui.Notices.Fail("Te faltan materiales."); return false; }
            if (!Spawn.Ground(at, out var ground)) { UltimoRefugio.Ui.Notices.Fail("El taller aún no está listo: acércate."); return false; }
            var model = new Model(entry.Model);
            if (!model.IsValid || !model.Request(1500)) { UltimoRefugio.Ui.Notices.Fail("Ese vehículo no está disponible."); return false; }
            var vehicle = World.CreateVehicle(model, ground + new Vector3(0f, 0f, 0.6f), heading);
            model.MarkAsNoLongerNeeded();
            if (vehicle == null || !vehicle.Exists()) { UltimoRefugio.Ui.Notices.Fail("No hay sitio para el vehículo."); return false; }
            vehicle.IsPersistent = true;
            _ledger.Pay(entry.Cost);
            _deliver(vehicle);
            UltimoRefugio.Ui.Notices.Good($"Compras {NameOf(entry)}: te espera delante del taller.");
            return true;
        }
    }
}
