using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// El taller Mad Max en el mundo: icono propio en el mapa, un mecánico que los infectados no atacan (mismo patrón que los
    /// servicios del refugio, creado por fases), una mesa de herramientas y coches de exhibición congelados. Aparece al acercarse.
    /// </summary>
    internal sealed class MadMaxWorkshop
    {
        private readonly MadMaxShop _shop;
        private readonly System.Func<int> _seed;
        private Blip _blip;
        private Ped _mechanic;
        private Prop _table;
        private readonly List<Vehicle> _display = new List<Vehicle>();
        private Vector3 _ground;
        private int _stage, _stageAt, _next;

        public MadMaxWorkshop(MadMaxShop shop, System.Func<int> seed)
        {
            _shop = shop;
            _seed = seed;
        }

        /// <summary>Suelo del taller si está montado; si no, el centro configurado.</summary>
        public Vector3 Center => _mechanic != null && _mechanic.Exists() ? _mechanic.Position : MadMaxSite.Center;
        public Vector3 Delivery => (_stage == 0 && _ground != Vector3.Zero ? _ground : MadMaxSite.Center) + MadMaxSite.DeliveryOffset;

        public bool Near(Ped player) => !player.IsInVehicle() && _mechanic != null && _mechanic.Exists() && !_mechanic.IsDead
            && _mechanic.Position.DistanceTo2D(player.Position) < MadMaxSite.Reach;

        public string Prompt(Ped player) => Near(player) ? "Pulsa ~INPUT_CONTEXT~ para hablar con el mecánico del taller" : null;

        public void Update(Ped player)
        {
            if (_blip == null || !_blip.Exists()) CreateBlip();
            Advance();
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + 1000;
            float distance = MadMaxSite.Center.DistanceTo2D(player.Position);
            bool present = _mechanic != null && _mechanic.Exists();
            if (distance < MadMaxSite.ShowRadius && !present) Create();
            else if (distance > MadMaxSite.HideRadius && present) Remove();
        }

        public void Clear()
        {
            Remove();
            if (_blip != null && _blip.Exists()) _blip.Delete();
            _blip = null;
        }

        private void CreateBlip()
        {
            _blip = World.CreateBlip(MadMaxSite.Center);
            _blip.Sprite = BlipSprite.Garage;
            _blip.Color = BlipColor.Orange;
            _blip.IsShortRange = false;
            _blip.Name = MadMaxSite.BlipName;
        }

        private void Create()
        {
            if (!Spawn.Ground(MadMaxSite.Center, out var ground)) return;
            var model = new Model(MadMaxSite.MechanicModel);
            if (!model.IsValid || !model.Request(500)) return;
            var ped = World.CreatePed(model, ground);
            model.MarkAsNoLongerNeeded();
            if (ped == null) return;
            ped.BlockPermanentEvents = true;
            ped.IsInvincible = true;
            ped.RelationshipGroup = Game.Player.Character.RelationshipGroup;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("taller madmax: mecanico");
            _mechanic = ped;
            _ground = ground;
            _stage = 1;
            _stageAt = Game.GameTime + 800;
        }

        // Una cosa por momento (escenario, mesa, cada coche) para no cargar el dibujado de golpe.
        private void Advance()
        {
            if (_stage == 0 || Game.GameTime < _stageAt) return;
            if (_mechanic == null || !_mechanic.Exists()) { _stage = 0; return; }
            _stageAt = Game.GameTime + 800;
            if (_stage == 1)
            {
                Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, _mechanic, "WORLD_HUMAN_CLIPBOARD", 0, true);
                _stage = 2;
            }
            else if (_stage == 2)
            {
                _table = Spawn.Prop(MadMaxSite.TableModel, _ground + new Vector3(0f, 1.1f, 0f), 0f);
                _stage = 3;
            }
            else if (_stage - 3 < MadMaxSite.Displays.Length) ShowCar(_stage++ - 3);
            else _stage = 0;
        }

        /// <summary>Coches de muestra: los pone y los quita el taller.</summary>
        public bool Owns(Vehicle vehicle) => _display.Contains(vehicle);

        private void ShowCar(int slot)
        {
            var list = _shop.Available;
            if (list.Count == 0 || !Pools.VehicleRoom) return;
            var (offset, heading) = MadMaxSite.Displays[slot];
            if (!Spawn.Ground(_ground + offset, out var at)) return;
            var entry = list[(System.Math.Abs(_seed()) + slot * 7) % list.Count];
            var model = new Model(entry.Model);
            if (!model.IsValid || !model.Request(800)) return;
            var car = World.CreateVehicle(model, at + new Vector3(0f, 0f, 0.5f), heading);
            model.MarkAsNoLongerNeeded();
            if (car == null || !car.Exists()) return;
            // Persistente para que ParkedCars no lo barra como coche suelto; se borra al irse el jugador.
            car.IsPersistent = true;
            car.IsEngineRunning = false;
            car.LockStatus = VehicleLockStatus.CannotBeTriedToEnter;
            car.IsInvincible = true;
            car.IsPositionFrozen = true;
            _display.Add(car);
        }

        private void Remove()
        {
            foreach (var car in _display.Where(c => c != null && c.Exists())) car.Delete();
            _display.Clear();
            if (_mechanic != null && _mechanic.Exists()) _mechanic.Delete();
            if (_table != null && _table.Exists()) _table.Delete();
            _mechanic = null;
            _table = null;
            _stage = 0;
        }
    }
}
