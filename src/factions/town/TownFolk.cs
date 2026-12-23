using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Camps;
using UltimoRefugio.Saves.Roster;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>La gente de una ciudad: tenderos, mando y vecinos de cada barrio.</summary>
    internal sealed class TownFolk
    {
        private sealed class District
        {
            public CampLife Life;
            public Vector3 Center;
            public Vector3? Fire;
            public readonly List<Bed> Beds = new List<Bed>();
        }

        private const float Roam = 44f;
        private readonly TownFrame _frame;
        private readonly RelationshipGroup _group;
        private readonly bool _army;
        private readonly Leader _leader;
        private readonly Attendants _attendants = new Attendants();
        private readonly Latecomers _latecomers = new Latecomers();
        private readonly Dictionary<Quarter, District> _districts = new Dictionary<Quarter, District>();
        private readonly List<Entity> _entities = new List<Entity>();
        private readonly List<Ped> _escorts = new List<Ped>();
        private readonly List<(Stall Kind, Vector3 Front)> _stalls = new List<(Stall, Vector3)>();

        public TownFolk(TownFrame frame, RelationshipGroup group, bool army, Leader leader)
        {
            _frame = frame;
            _group = group;
            _army = army;
            _leader = leader;
            foreach (var life in TownPlan.Lives)
                _districts[life.Q] = new District
                {
                    Life = new CampLife(life.Radius, life.Leash), Center = Ground(new Vector2(life.X, life.Y)),
                };
        }

        public IEnumerable<(Stall Kind, Vector3 Front)> Stalls => _stalls;
        public IEnumerable<Ped> Escorts => _escorts.Where(p => p.Exists());
        public IEnumerable<Ped> Townsfolk => _attendants.People.Where(p => p != _leader.Ped)
            .Concat(_districts.Values.SelectMany(d => d.Life.People)).Where(p => p.Exists());
        public IEnumerable<Ped> People => _entities.OfType<Ped>().Where(p => p.Exists());

        /// <summary>Puebla el edificio recién levantado.</summary>
        public void Settle(PlacedLot lot)
        {
            foreach (var post in lot.Lot.Plan.Posts) Hire(lot, post);
            if (!_districts.TryGetValue(lot.Lot.Quarter, out var district)) return;
            foreach (var bed in lot.Lot.Plan.Beds)
                district.Beds.Add(MakeBed(Bedding.Simple, Ground(lot.Local(bed.X, bed.Y)),
                    _frame.Heading(lot.Heading + bed.Heading)));
            if (lot.Lot.Plan.Hearth) district.Fire = Ground(lot.At);
        }

        /// <summary>Los vecinos llegan cuando la obra está terminada.</summary>
        public void Populate()
        {
            foreach (var life in TownPlan.Lives)
            {
                var district = _districts[life.Q];
                district.Life.SetStalls(_stalls.Select(s => s.Front).ToList());
                district.Life.SetBeds(district.Beds);
                // Se mueven por toda la fortaleza, no solo por su barrio.
                district.Life.SetRoam(Ground(Vector2.Zero), Roam);
                district.Life.SetFire(district.Fire ?? district.Center);
                for (int i = 0; i < life.Neighbours; i++)
                {
                    if (!Placement.Near(district.Center, Spawn.Around(district.Center, 2f, 5f), out var spot)) continue;
                    string id = $"t:{district.Center.X:0}:{district.Center.Y:0}:{i}";
                    if (Fallen.Has(id)) continue;
                    Arrive(CampPeople.Settler(), spot, false, ped =>
                    {
                        Fallen.Watch(ped, id);
                        Arsenal.Settler(ped);
                        district.Life.Add(ped);
                    });
                }
            }
        }

        public void Update()
        {
            foreach (var district in _districts.Values) district.Life.Update(district.Center);
            _attendants.Update();
            _latecomers.Update();
        }

        public void Demolish()
        {
            foreach (var entity in _entities.Where(e => e.Exists())) entity.Delete();
            _entities.Clear();
            _escorts.Clear();
            _stalls.Clear();
            _attendants.Forget();
            _latecomers.Forget();
            foreach (var district in _districts.Values) district.Life.Forget();
            _leader.Ped = null;
        }

        private void Hire(PlacedLot lot, Post post)
        {
            var spot = Ground(lot.Local(post.X, post.Y));
            float facing = _frame.Heading(lot.Heading + post.Heading);
            string id = $"t:{spot.X:0}:{spot.Y:0}:{(int)post.Role}";
            if (Fallen.Has(id))
            {
                if (post.Role != Role.Leader && post.Role != Role.Escort && post.Stall is Stall empty)
                    _stalls.Add((empty, Ground(lot.Local(post.FrontX, post.FrontY))));
                return;
            }
            if (post.Role == Role.Leader)
                Arrive(_leader.Model, spot, true, ped =>
                {
                    _attendants.Add(ped, spot, _leader.Activity, facing, default(Bed), false);
                    _leader.Ped = ped;
                });
            else if (post.Role == Role.Escort)
                Arrive(post.Model, spot, true, ped =>
                {
                    Fallen.Watch(ped, id);
                    _attendants.Add(ped, spot, post.Activity, facing, default(Bed), false);
                    Arsenal.Give(ped, _army ? WeaponHash.CarbineRifle : WeaponHash.PumpShotgun, 300, true);
                    ped.Armor = 100;
                    _escorts.Add(ped);
                });
            else
            {
                var bed = MakeBed(Bedding.Cot, Ground(lot.Local(post.BedX ?? post.X, post.BedY ?? post.Y - 1.6f)), facing);
                Arrive(post.Model, spot, false, ped =>
                {
                    Fallen.Watch(ped, id);
                    _attendants.Add(ped, spot, post.Activity, facing, bed);
                });
                if (post.Stall is Stall stall) _stalls.Add((stall, Ground(lot.Local(post.FrontX, post.FrontY))));
            }
        }

        private void Arrive(string model, Vector3 at, bool essential, System.Action<Ped> settle) => _latecomers.Try(() =>
        {
            var ped = CampPeople.Create(model, at, essential);
            if (ped == null) return false;
            ped.RelationshipGroup = _group;
            Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
            _entities.Add(ped);
            settle(ped);
            return true;
        });

        private Bed MakeBed(string[] models, Vector3 at, float heading)
        {
            var bed = Bedding.Make(models, at, heading, out var prop);
            if (prop != null) _entities.Add(prop);
            return bed;
        }

        private Vector3 Ground(Vector2 local)
        {
            var at = _frame.World(local);
            return Spawn.Ground(at, out var ground) ? ground : at;
        }
    }
}
