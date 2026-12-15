using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;
using UltimoRefugio.Config;

namespace UltimoRefugio.Survivors
{
    /// <summary>Tiradores en lo alto: no se mueven de su puesto y barren lo que se acerca.</summary>
    internal sealed class Snipers
    {
        private const float Range = 100f;
        private static readonly WeaponHash[] Long = { WeaponHash.Musket, WeaponHash.SniperRifle, WeaponHash.CarbineRifle };

        private readonly Dictionary<int, Ped> _posted = new Dictionary<int, Ped>();

        public void Update(IEnumerable<(Prop Tower, bool Military)> posts, IEnumerable<Ped> infected, RelationshipGroup loyal,
            RelationshipGroup hostile, bool hunted)
        {
            var standing = posts.Where(p => p.Tower.Exists()).ToList();
            foreach (var key in _posted.Keys.Where(k => standing.All(p => p.Tower.Handle != k)).ToList()) Remove(key);
            var enemies = infected.Where(p => p.Exists() && !p.IsDead).ToList();
            foreach (var (tower, military) in standing)
            {
                if (!_posted.TryGetValue(tower.Handle, out var ped))
                {
                    Post(tower, military, loyal);
                    continue;
                }
                if (!ped.Exists() || ped.IsDead) continue;
                ped.RelationshipGroup = hunted ? hostile : loyal;
                if (ped.IsInCombat) continue;
                if (hunted) ped.Task.FightAgainst(Game.Player.Character);
                else if (enemies.FirstOrDefault(e => e.Position.DistanceTo(ped.Position) < Range) is Ped target)
                    ped.Task.FightAgainst(target);
            }
        }

        public void Clear()
        {
            foreach (int key in _posted.Keys.ToList()) Remove(key);
        }

        private void Post(Prop tower, bool military, RelationshipGroup loyal)
        {
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, tower.Model.Hash, min, max);
            var roof = tower.Position + new Vector3(0f, 0f, max.GetResult<Vector3>().Z + 0.1f);
            if (roof.DistanceTo(Game.Player.Character.Position) < 10f) return;
            // Soldados en lo militar; en un campamento, vecinos con arma larga.
            var ped = military ? Outposts.Soldier(roof) : Camps.CampPeople.Create(Camps.CampPeople.Settler(), roof, true);
            if (ped == null) return;
            ped.IsPersistent = true;
            ped.RelationshipGroup = loyal;
            ped.Weapons.Give(military ? WeaponHash.MarksmanRifle : Long[Spawn.Next(0, Long.Length)], 600, true, true);
            ped.CanRagdoll = false;
            // No baja de su contenedor.
            Function.Call(Hash.SET_PED_SPHERE_DEFENSIVE_AREA, ped, roof.X, roof.Y, roof.Z, 1.2f, false, false);
            // Quieto donde está: ni persigue ni busca cobertura abajo.
            Function.Call(Hash.SET_PED_COMBAT_MOVEMENT, ped, 0);
            Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 5, true);
            Function.Call(Hash.SET_PED_SEEING_RANGE, ped, Range);
            Function.Call(Hash.SET_PED_HEARING_RANGE, ped, Range);
            Function.Call(Hash.SET_PED_ACCURACY, ped, 60);
            ped.Task.GuardCurrentPosition();
            GroundKeeper.Exempt(ped);
            _posted[tower.Handle] = ped;
        }

        private void Remove(int key)
        {
            if (_posted[key].Exists()) _posted[key].Delete();
            _posted.Remove(key);
        }
    }
}
