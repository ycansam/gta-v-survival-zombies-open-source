using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Saves.Roster;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Camps
{
    internal enum Service { Comedor, Enfermeria, Taller }

    /// <summary>Acampada de refugiados junto a un puesto militar: tiendas, hoguera y gente.</summary>
    internal sealed class RefugeeCamp
    {
        private static readonly (string Model, float X, float Y, float Heading)[] Layout =
        {
            ("prop_skid_tent_01", -7f, 4f, 40f), ("prop_skid_tent_03", 0f, 8f, 0f), ("prop_skid_tent_01", 7f, 4f, -40f),
            ("prop_skid_tent_03", -9f, -3f, 90f), ("prop_skid_tent_01", 9f, -3f, -90f), ("prop_beach_fire", 0f, 0f, 0f),
            ("prop_table_04", -5f, -3f, 20f), ("prop_cs_cardbox_01", -5.8f, -3.8f, 0f), ("prop_table_04", 5f, -3f, -20f),
            ("prop_ld_health_pack", 5.6f, -3.8f, 0f), ("prop_toolchest_01", 0f, -8f, 0f),
            // Puestos del mercado: armas, comida y trueque.
            ("prop_table_04", -6.5f, -8.5f, 0f), ("prop_box_ammo04a", -7.6f, -8.5f, 0f), ("prop_table_04", 6.5f, -8.5f, 0f),
            ("prop_cs_cardbox_01", 7.6f, -8.5f, 0f), ("prop_table_04", -4.5f, 8.5f, 0f), ("prop_toolchest_01", -3.4f, 8.8f, 0f),
            ("prop_skid_chair_01", 2.6f, 0f, 90f), ("prop_skid_chair_01", -1.3f, 2.25f, -150f),
            ("prop_skid_chair_01", -1.3f, -2.25f, -30f),
        };
        private const int Residents = 14;
        private const float Inner = 12.5f;
        // Dos sacos en cada tienda y cuatro a los lados, lejos de la hoguera y de los puestos.
        private static readonly (float X, float Y)[] Beds =
        {
            (-7.6f, 3.5f), (-6.4f, 4.5f), (-0.8f, 8f), (0.8f, 8f), (6.4f, 4.5f), (7.6f, 3.5f), (-9f, -3.8f),
            (-9f, -2.2f), (9f, -2.2f), (9f, -3.8f), (-10.5f, 1.5f), (-10.5f, -0.8f), (10.5f, 1.5f), (10.5f, -0.8f),
        };
        private static readonly (float X, float Y) GuestSpot = (0f, 10.8f);

        /// <summary>La cama que se alquila.</summary>
        public Bed Guest { get; private set; }

        private static readonly (float X, float Y)[] Stalls = { (-5.6f, -7.3f), (5.6f, -7.3f), (-3.9f, 7.3f) };
        private readonly Latecomers _latecomers = new Latecomers();
        private readonly CampLife _life = new CampLife();
        private readonly Attendants _attendants = new Attendants();
        // Detrás de cada mesa o taller: comedor, enfermería y taller.
        private static readonly (float X, float Y, string Model, string Activity)[] Staff =
        {
            (-4.6f, -4.2f, "a_f_m_fatwhite_01", "WORLD_HUMAN_CLIPBOARD"),
            (4.6f, -4.2f, "s_f_y_scrubs_01", "WORLD_HUMAN_CLIPBOARD"),
            (0f, -9.2f, "s_m_m_autoshop_02", "WORLD_HUMAN_HAMMERING"),
            (-6.9f, -9.4f, "s_m_y_ammucity_01", "WORLD_HUMAN_STAND_IMPATIENT"),
            (6.9f, -9.4f, "s_m_m_linecook", "WORLD_HUMAN_HANG_OUT_STREET"),
            (-4.9f, 9.5f, "a_m_m_hillbilly_02", "WORLD_HUMAN_SMOKING"),
        };

        private readonly List<Entity> _entities = new List<Entity>();

        private double _turn;

        public RefugeeCamp(Vector3 center) => Center = Home = center;

        private Vector3 Home { get; set; }

        /// <summary>Cambia el sitio de un campamento que aún no se ha levantado (o lo tira).</summary>
        public void MoveTo(Vector3 center)
        {
            if (Built) Demolish();
            Center = Home = center;
        }

        public Vector3 Center { get; private set; }
        public bool Built => _entities.Count > 0;
        public IEnumerable<Ped> People => _life.People.Concat(_attendants.People);
        public IEnumerable<Ped> Neighbours => _life.People;

        public void Animate()
        {
            _life.Update(Center);
            _attendants.Update();
            _latecomers.Update();
        }

        public Vector3 Station(Service service) => Center + Placement.Rotate(
            service == Service.Comedor ? new Vector3(-5f, -3f, 0f)
            : service == Service.Enfermeria ? new Vector3(5f, -3f, 0f) : new Vector3(0f, -8f, 0f), _turn);

        /// <summary>Dónde se planta el cliente de cada puesto de comercio.</summary>
        public IEnumerable<(Stall Kind, Vector3 Front)> StallFronts => Stalls.Select((s, i) =>
            ((Stall)i, Center + Placement.Rotate(new Vector3(s.X, s.Y, 0f), _turn)));

        // La orientación que deja menos cosas metidas en paredes o desniveles.
        private double BestTurn(Vector3 ground) => Enumerable.Range(0, 8).Select(i => i * Math.PI / 4)
            .OrderByDescending(turn => Layout.Count(l => Placement.Open(ground,
                ground + Placement.Rotate(new Vector3(l.X, l.Y, 0f), turn), out _))).First();

        public void Build(Ped player, RelationshipGroup group, SiteMemory sites)
        {
            if (!sites.Find(Home, out var ground)) return;
            Center = ground;
            _turn = BestTurn(ground);
            // La gente antes que las tiendas: así nada les estorba al buscar sitio.
            int clerk = 0;
            foreach (var (x, y, name, activity) in Staff)
            {
                string id = $"c:{Home.X:0}:{Home.Y:0}:s{clerk++}";
                if (!Fallen.Has(id) && Spot(ground, new Vector3(x, y, 0f), out var post))
                    {
                    // Todos miran hacia el centro, con su mesa por delante.
                    float facing = (float)(Math.Atan2(ground.Y - post.Y, ground.X - post.X) * 180.0 / Math.PI) - 90f;
                    // Duerme un par de pasos por detrás de su mesa.
                    var back = post - ground;
                    back.Z = 0f;
                    back.Normalize();
                    var bed = MakeBed(Bedding.Cot, post + back * 1.6f, facing);
                    _latecomers.Try(() => Arrive(name, post, group, ped =>
                    {
                        _attendants.Add(ped, post, activity, facing, bed);
                        Fallen.Watch(ped, id);
                    }));
                }
            }
            for (int i = 0; i < Residents; i++)
            {
                double angle = i * Math.PI * 2 / Residents;
                var local = new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * (i % 2 == 0 ? 3f : 7f);
                string id = $"c:{Home.X:0}:{Home.Y:0}:r{i}";
                if (!Fallen.Has(id) && Spot(ground, local, out var point))
                    _latecomers.Try(() => Arrive(CampPeople.Settler(), point, group, ped =>
                    {
                        Arsenal.Settler(ped);
                        _life.Add(ped);
                        Fallen.Watch(ped, id);
                    }));
            }
            foreach (var (model, x, y, heading) in Layout)
            {
                if (!Placement.Open(ground, ground + Placement.Rotate(new Vector3(x, y, 0f), _turn), out var spot)) continue;
                var prop = Spawn.Prop(model, spot, heading + (float)(_turn * 180.0 / Math.PI));
                if (prop != null) _entities.Add(prop);
            }
            _life.SetStalls(StallFronts.Select(s => s.Front).ToList());
            _life.SetFire(ground);
            var beds = new List<Bed>();
            // Sin rayos de por medio: van dentro de las tiendas.
            foreach (var (x, y) in Beds)
                if (Spawn.Ground(ground + Placement.Rotate(new Vector3(x, y, 0f), _turn), out var at))
                    beds.Add(MakeBed(Bedding.Simple, at, (float)(_turn * 180.0 / Math.PI)));
            if (Spawn.Ground(ground + Placement.Rotate(new Vector3(GuestSpot.X, GuestSpot.Y, 0f), _turn), out var guest))
                Guest = MakeBed(Bedding.Cot, guest, (float)(_turn * 180.0 / Math.PI));
            _life.SetBeds(beds);
        }

        private Bed MakeBed(string[] models, Vector3 at, float heading)
        {
            var bed = Bedding.Make(models, at, heading, out var prop);
            if (prop != null) _entities.Add(prop);
            return bed;
        }

        // Un hueco libre junto al punto pedido que siga dentro del cerco.
        private bool Spot(Vector3 ground, Vector3 local, out Vector3 spot) =>
            Placement.Near(ground, ground + Placement.Rotate(local, _turn), out spot) && spot.DistanceTo2D(ground) <= Inner;

        private bool Arrive(string model, Vector3 at, RelationshipGroup group, Action<Ped> settle)
        {
            var ped = CampPeople.Create(model, at);
            if (ped == null) return false;
            ped.RelationshipGroup = group;
            settle(ped);
            _entities.Add(ped);
            return true;
        }

        public void Demolish()
        {
            foreach (var entity in _entities.Where(e => e.Exists())) entity.Delete();
            _entities.Clear();
            _life.Forget();
            _attendants.Forget();
            _latecomers.Forget();
        }
    }
}
