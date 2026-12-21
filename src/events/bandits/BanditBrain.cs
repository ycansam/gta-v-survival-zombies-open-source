using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events.Bandits
{
    /// <summary>
    /// La cabeza de un grupo de bandidos: roles, cobertura, aviso entre ellos, flanqueo y retirada de heridos.
    /// La huida ante los infectados la lleva BanditPanic.
    /// </summary>
    internal sealed class BanditBrain
    {
        private readonly Encounter _group;
        private readonly BanditPanic _panic;
        private readonly BanditPatrol _patrol;
        private readonly Dictionary<int, int> _role = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _flankBack = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _woundedAt = new Dictionary<int, int>();
        private int _nextThink, _nextFlank;
        private bool _alerted;

        public BanditBrain(Encounter group)
        {
            _group = group;
            _panic = new BanditPanic(group);
            _patrol = new BanditPatrol(group);
        }

        public bool Fleeing => _panic.Fleeing;

        public void Update(Ped player, System.Func<List<Vector3>> infected)
        {
            foreach (var ped in _group.Alive) Equip(ped);
            if (_panic.Update(player, infected)) return;
            if (Game.GameTime < _nextThink) return;
            _nextThink = Game.GameTime + BanditSettings.ThinkMs;
            Alert(player);
            if (!_alerted && _group.Patrol) _patrol.Update(player);
            Retreat(player);
            Flank(player);
        }

        /// <summary>Roles y atributos de combate, una sola vez por bandido.</summary>
        private void Equip(Ped ped)
        {
            if (_role.ContainsKey(ped.Handle)) return;
            int role = _role.Count == 0 ? 0 : 1 + (_role.Count - 1) % 2;   // el líder distrae; el resto rodea o apoya
            _role[ped.Handle] = role;
            Function.Call(Hash.SET_PED_COMBAT_ABILITY, ped, 1);
            Function.Call(Hash.SET_PED_ACCURACY, ped, Spawn.Next(BanditSettings.AccuracyMin, BanditSettings.AccuracyMax + 1) + BanditSettings.AccuracyBonus[_group.Rarity]);
            Function.Call(Hash.SET_PED_SHOOT_RATE, ped, BanditSettings.ShootRate);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 0, true);   // usa cobertura
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 3, true);   // baja del coche
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 12, true);  // dispara a ciegas desde cobertura
            // 0 distrae (avanza, media distancia), 1 rodea (avanza, cerca), 2 apoya (defensivo, lejos).
            Function.Call(Hash.SET_PED_COMBAT_MOVEMENT, ped, role == 2 ? 1 : 2);
            Function.Call(Hash.SET_PED_COMBAT_RANGE, ped, role == 0 ? 1 : role == 1 ? 0 : 2);
        }

        /// <summary>Cuando uno ve al jugador o está luchando, avisa a los que estén a unos 40 m.</summary>
        private void Alert(Ped player)
        {
            if (_alerted) return;
            var alive = _group.Alive.ToList();
            var spotter = alive.FirstOrDefault(p => p.Position.DistanceTo(player.Position) < 70f
                && (p.IsInCombat || p.Position.DistanceTo(player.Position) < BanditSettings.DetectRadius || Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, p, player, 17)));
            if (spotter == null) return;
            _alerted = true;
            if (!spotter.IsInCombat) spotter.Task.FightAgainst(player);
            foreach (var mate in alive.Where(p => p.Handle != spotter.Handle && !p.IsInCombat
                && p.Position.DistanceTo(spotter.Position) < BanditSettings.AlertRadius))
                mate.Task.FightAgainst(player);
        }

        /// <summary>Los muy heridos buscan cobertura un rato si queda alguien que cubra.</summary>
        private void Retreat(Ped player)
        {
            var alive = _group.Alive.ToList();
            if (alive.Count < 2) return;
            foreach (var ped in alive.Where(p => p.Health < p.MaxHealth * BanditSettings.WoundedFraction && !p.IsInVehicle()))
            {
                if (_woundedAt.TryGetValue(ped.Handle, out int at) && Game.GameTime - at < BanditSettings.WoundedCooldownMs) continue;
                _woundedAt[ped.Handle] = Game.GameTime;
                Function.Call(Hash.TASK_SEEK_COVER_FROM_PED, ped, player, BanditSettings.CoverMs, false);
            }
        }

        /// <summary>Los que rodean van a un lado del jugador mientras el resto lo distrae; luego vuelven al combate.</summary>
        private void Flank(Ped player)
        {
            foreach (var pair in _flankBack.ToList())
            {
                if (Game.GameTime < pair.Value) continue;
                _flankBack.Remove(pair.Key);
                var ped = _group.Alive.FirstOrDefault(p => p.Handle == pair.Key);
                if (ped != null) ped.Task.FightAgainst(player);
            }
            if (Game.GameTime < _nextFlank) return;
            _nextFlank = Game.GameTime + BanditSettings.FlankEveryMs;
            int side = 1;
            foreach (var ped in _group.Alive)
            {
                if (!_role.TryGetValue(ped.Handle, out int role) || role != 1 || ped.IsInVehicle()
                    || _flankBack.ContainsKey(ped.Handle)) continue;
                float distance = ped.Position.DistanceTo(player.Position);
                if (distance < BanditSettings.FlankMin || distance > BanditSettings.FlankMax) continue;
                var toPlayer = (player.Position - ped.Position).Normalized;
                var across = new Vector3(-toPlayer.Y, toPlayer.X, 0f) * (BanditSettings.FlankSide * side);
                side = -side;
                var goal = player.Position + across - toPlayer * 4f;
                Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, goal.X, goal.Y, goal.Z, 2f,
                    BanditSettings.FlankReturnMs, 3f, false, 0f);
                _flankBack[ped.Handle] = Game.GameTime + BanditSettings.FlankReturnMs;
            }
        }
    }
}
