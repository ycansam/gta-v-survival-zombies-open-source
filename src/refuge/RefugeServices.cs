using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Camps;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Refuges
{
    /// <summary>
    /// Los servicios del refugio propio: un médico y un cocinero desde la primera mejora, y un mecánico
    /// con la segunda. Cada uno abre su puesto de trueque (se paga con objetos). Aparecen al acercarse.
    /// </summary>
    internal sealed class RefugeServices
    {
        private const float ShowRadius = 70f, HideRadius = 110f, Reach = 2.4f;

        private sealed class Service
        {
            public string Name, Model, Table;
            public Stall Stall;
            public int MinLevel;
            public Vector3 Offset;
            public Ped Ped;
            public Prop Prop;
            /// <summary>Qué falta por poner, por fases: 1 el escenario del ped, 2 la mesa (se espacian para no cargar el dibujado de golpe).</summary>
            public int Stage, StageAt;
            public Vector3 TableAt;
        }

        // El mecánico usaba `s_m_m_autoshop_01`, que ningún otro sistema del mod crea: cuatro cierres del juego en el hilo de dibujado llegaron
        // menos de un segundo después de crearlo. `s_m_y_armymech_01` ya sale en la Guardia con este mismo escenario.
        private readonly Refuge _refuge;
        private readonly TradeMenu _trade;
        private readonly List<Service> _services = new List<Service>
        {
            new Service { Name = "el médico", Model = "s_m_m_doctor_01", Table = "prop_table_03", Stall = Stall.Farmacia, MinLevel = 1, Offset = new Vector3(4f, 3f, 0f) },
            new Service { Name = "el cocinero", Model = "s_m_y_chef_01", Table = "prop_table_04", Stall = Stall.Comida, MinLevel = 1, Offset = new Vector3(-4f, 3f, 0f) },
            new Service { Name = "el mecánico", Model = "s_m_y_armymech_01", Table = "prop_tool_box_04", Stall = Stall.Chatarra, MinLevel = 2, Offset = new Vector3(0f, -5f, 0f) },
        };
        private int _next;

        public RefugeServices(Refuge refuge, TradeMenu trade)
        {
            _refuge = refuge;
            _trade = trade;
        }

        public void Update(Ped player)
        {
            foreach (var service in _services) Advance(service);
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + 1000;
            if (!(_refuge.Position is Vector3 home)) { Clear(); return; }
            foreach (var service in _services)
            {
                float distance = home.DistanceTo2D(player.Position);
                bool wanted = _refuge.Level >= service.MinLevel && distance < ShowRadius;
                bool present = service.Ped != null && service.Ped.Exists();
                if (wanted && !present) Create(service, home);
                else if (present && (distance > HideRadius || _refuge.Level < service.MinLevel)) Remove(service);
            }
        }

        public string Prompt(Ped player)
        {
            var service = Near(player);
            return service == null ? null : $"Pulsa ~INPUT_CONTEXT~ para hablar con {service.Name}";
        }

        public bool Use(Ped player)
        {
            var service = Near(player);
            if (service == null) return false;
            _trade.Open(service.Stall, service.Ped.Position);
            return true;
        }

        public void Clear()
        {
            foreach (var service in _services) Remove(service);
        }

        private Service Near(Ped player) => player.IsInVehicle() ? null : _services.FirstOrDefault(s => s.Ped != null
            && s.Ped.Exists() && !s.Ped.IsDead && s.Ped.Position.DistanceTo2D(player.Position) < Reach);

        private static void Create(Service service, Vector3 home)
        {
            if (!Spawn.Ground(home + service.Offset, out var ground)) return;
            var model = new Model(service.Model);
            if (!model.IsValid || !model.Request(500)) return;
            var ped = World.CreatePed(model, ground);
            model.MarkAsNoLongerNeeded();
            if (ped == null) return;
            ped.BlockPermanentEvents = true;
            ped.IsInvincible = true;
            ped.RelationshipGroup = Game.Player.Character.RelationshipGroup;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("refugio: ped de " + service.Name);
            service.Ped = ped;
            service.TableAt = ground + new Vector3(0f, 1.1f, 0f);
            service.Stage = 1;
            service.StageAt = Game.GameTime + 800;
        }

        // Dos cierres del juego en el hilo de dibujado llegaron décimas de segundo después de crear a la vez el ped, su escenario y su mesa:
        // ahora cada cosa se pone en un momento distinto.
        private static void Advance(Service service)
        {
            if (service.Stage == 0 || Game.GameTime < service.StageAt) return;
            if (service.Ped == null || !service.Ped.Exists()) { service.Stage = 0; return; }
            if (service.Stage == 1)
            {
                UltimoRefugio.Diagnostics.Breadcrumb.Step("refugio: escenario de " + service.Name);
                GTA.Native.Function.Call(GTA.Native.Hash.TASK_START_SCENARIO_IN_PLACE, service.Ped, "WORLD_HUMAN_CLIPBOARD", 0, true);
                service.Stage = 2;
                service.StageAt = Game.GameTime + 800;
            }
            else
            {
                UltimoRefugio.Diagnostics.Breadcrumb.Step("refugio: mesa de " + service.Name);
                service.Prop = Spawn.Prop(service.Table, service.TableAt, 0f);
                service.Stage = 0;
            }
        }

        private static void Remove(Service service)
        {
            if (service.Ped != null && service.Ped.Exists()) service.Ped.Delete();
            if (service.Prop != null && service.Prop.Exists()) service.Prop.Delete();
            service.Ped = null;
            service.Prop = null;
            service.Stage = 0;
        }
    }
}
