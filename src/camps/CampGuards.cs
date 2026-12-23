using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Saves.Roster;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Camps
{
    /// <summary>
    /// Vigilantes en las entradas de cada campamento: soldados en los de refugiados de una base,
    /// vecinos armados en los civiles.
    /// </summary>
    internal sealed class CampGuards
    {
        private static readonly WeaponHash[] Arms =
            { WeaponHash.PumpShotgun, WeaponHash.CarbineRifle, WeaponHash.Pistol, WeaponHash.DoubleBarrelShotgun };

        private readonly Dictionary<Vector3, List<Ped>> _posted = new Dictionary<Vector3, List<Ped>>();

        private readonly Dictionary<Vector3, Latecomers> _missing = new Dictionary<Vector3, Latecomers>();

        public IEnumerable<Ped> People => _posted.Values.SelectMany(g => g).Where(p => p.Exists());

        public void Update(IEnumerable<Enclosure> camps, RelationshipGroup group)
        {
            var standing = camps.ToList();
            foreach (var key in _posted.Keys.Where(k => standing.All(c => c.Center != k)).ToList()) Remove(key);
            foreach (var camp in standing.Where(c => !_posted.ContainsKey(c.Center))) Post(camp, group);
            foreach (var missing in _missing.Values) missing.Update();
        }

        public void Clear()
        {
            foreach (var key in _posted.Keys.ToList()) Remove(key);
        }

        private void Post(Enclosure camp, RelationshipGroup group)
        {
            bool military = OutpostSettings.All.Any(o => o.Military && o.Position.DistanceTo2D(camp.Center) < 90f);
            if (!Spawn.Ground(camp.Center, out var middle)) return;
            var guards = _posted[camp.Center] = new List<Ped>();
            var missing = _missing[camp.Center] = new Latecomers();
            int post = 0;
            foreach (var (at, heading) in camp.GatePosts())
            {
                string id = Id(camp, post++);
                if (!Fallen.Has(id) && Placement.Near(middle, at, out var point))
                    missing.Try(() => Enlist(guards, point, heading, group, military, id));
            }
            if (!military) return;
            // Dos soldados fijos por dentro.
            foreach (float side in new[] { -5f, 5f })
            {
                string id = Id(camp, post++);
                if (!Fallen.Has(id) && Placement.Near(middle, middle + new Vector3(side, 0f, 0f), out var point))
                    missing.Try(() => Enlist(guards, point, 0f, group, true, id));
            }
        }

        private static bool Enlist(List<Ped> guards, Vector3 point, float heading, RelationshipGroup group,
            bool military, string id)
        {
            var ped = CampPeople.Create(military ? "s_m_y_marine_03" : CampPeople.Settler(), point, true);
            if (ped == null) return false;
            ped.RelationshipGroup = group;
            if (military) Arsenal.Soldier(ped);
            else Arsenal.Give(ped, Arms[Spawn.Next(0, Arms.Length)], 200, true);
            ped.Armor = military ? 100 : 40;
            Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
            UltimoRefugio.Survivors.Tactics.Lively(ped);
            Function.Call(Hash.SET_PED_ACCURACY, ped, 75);
            Function.Call(Hash.SET_PED_SEEING_RANGE, ped, military && UltimoRefugio.Diagnostics.Switches.On("defensa_refugio") ? 100f : 80f);
            if (military && UltimoRefugio.Diagnostics.Switches.On("defensa_refugio")) Function.Call(Hash.SET_PED_COMBAT_RANGE, ped, 2);
            Function.Call(Hash.SET_PED_INFINITE_AMMO_CLIP, ped, true);
            ped.Heading = heading;
            if (military) Stationed.Hold(ped);
            else ped.Task.GuardCurrentPosition();
            guards.Add(ped);
            Fallen.Watch(ped, id);
            return true;
        }

        private static string Id(Enclosure camp, int post) => $"g:{camp.Center.X:0}:{camp.Center.Y:0}:{post}";

        private void Remove(Vector3 key)
        {
            // Nunca desaparecen a la vista: se espera a que nadie los vea.
            if (_posted[key].Any(p => p.Exists() && p.IsOnScreen)) return;
            foreach (var ped in _posted[key].Where(p => p.Exists())) ped.Delete();
            _posted.Remove(key);
            _missing.Remove(key);
        }
    }
}
