using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Survivors
{
    /// <summary>Los miembros de la comunidad que acompañan al jugador.</summary>
    internal sealed class Companions
    {
        private readonly Dictionary<Member, Ped> _peds = new Dictionary<Member, Ped>();
        private readonly Community _community;
        private readonly Factions _factions;

        public Companions(Community community, Factions factions)
        {
            _community = community;
            _factions = factions;
        }

        public IEnumerable<Ped> Peds => _peds.Values;

        public bool IsFull => _community.Members.Count >= SurvivalSettings.MaxCompanions;

        /// <summary>Recupera a los miembros que no tienen cuerpo en el mundo.</summary>
        public void Restore(Ped player)
        {
            foreach (var member in _community.Members.Where(m => !_peds.ContainsKey(m)).ToList())
            {
                var point = World.GetSafeCoordForPed(Spawn.Around(player.Position, 2f, 6f), false, 16);
                var ped = point == GTA.Math.Vector3.Zero ? null : World.CreateRandomPed(point);
                if (ped == null) continue;
                Arsenal.Civilian(ped, true);
                Follow(player, member, ped);
            }
        }

        public void Recruit(Ped player, Ped survivor)
        {
            var member = _community.Join();
            Follow(player, member, survivor);
            GTA.UI.Notification.Show($"{member.Name} ({member.Skill}) se une al grupo.");
        }

        public void Prune()
        {
            foreach (var pair in _peds.Where(p => !p.Value.Exists() || p.Value.IsDead).ToList())
            {
                if (pair.Value.Exists()) pair.Value.MarkAsNoLongerNeeded();
                _peds.Remove(pair.Key);
                _community.Lose(pair.Key);
                GTA.UI.Notification.Show($"{pair.Key.Name} ha muerto.");
            }
        }

        public void Clear()
        {
            foreach (var ped in _peds.Values.Where(p => p.Exists())) ped.Delete();
            _peds.Clear();
        }

        private void Follow(Ped player, Member member, Ped ped)
        {
            ped.IsPersistent = true;
            ped.RelationshipGroup = _factions.Survivors;
            if (member.Skill == Skill.Soldado) ped.Armor = 100;
            ped.Task.ClearAll();
            Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
            UltimoRefugio.Survivors.Tactics.Lively(ped);
            int group = Function.Call<int>(Hash.GET_PED_GROUP_INDEX, player);
            Function.Call(Hash.SET_PED_AS_GROUP_MEMBER, ped, group);
            _peds[member] = ped;
        }
    }
}
