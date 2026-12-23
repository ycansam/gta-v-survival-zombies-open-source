using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Saves.Roster;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Survivors
{
    /// <summary>Los miembros de la comunidad que acompañan al jugador.</summary>
    internal sealed class Companions
    {
        private readonly Dictionary<Member, Ped> _peds = new Dictionary<Member, Ped>();
        private readonly List<Ped> _leaving = new List<Ped>();
        private readonly Community _community;
        private readonly Factions _factions;

        public Companions(Community community, Factions factions)
        {
            _community = community;
            _factions = factions;
        }

        public IEnumerable<Ped> Peds => _peds.Values;

        // Cómo estaba cada uno al guardar, hasta que vuelve a tener cuerpo.
        private readonly Dictionary<string, ActorRecord> _saved = new Dictionary<string, ActorRecord>();

        public string SaveLine => GroupRecord.Line("companions", _community.Members.Select(m =>
        {
            var record = new GroupRecord(m.Name);
            if (_peds.TryGetValue(m, out var ped) && ped.Exists() && !ped.IsDead) record.Actors.Add(Actors.Capture(ped));
            else if (_saved.TryGetValue(m.Name, out var actor)) record.Actors.Add(actor);
            return record;
        }).Where(r => r.Actors.Count > 0));

        public void RestoreSaved(IEnumerable<string> entries)
        {
            foreach (var record in GroupRecord.List(entries))
                if (record.Actors.Count > 0) _saved[record.Head[0]] = record.Actors[0];
        }

        public bool IsFull => _community.Members.Count >= SurvivalSettings.MaxCompanions;

        /// <summary>Recupera a los miembros que no tienen cuerpo en el mundo.</summary>
        public void Restore(Ped player)
        {
            foreach (var member in _community.Members.Where(m => !_peds.ContainsKey(m)).ToList())
            {
                // En su sitio si el jugador reaparece cerca de él; si no, a su lado.
                if (_saved.TryGetValue(member.Name, out var actor) && Actors.At(actor).DistanceTo(player.Position) < 150f)
                {
                    if (!Spawn.Ground(Actors.At(actor), out _)) continue;
                    var back = Actors.Create(actor);
                    if (back == null) continue;
                    Arsenal.Civilian(back, true);
                    Follow(player, member, back);
                    Actors.Restore(back, actor);
                    _saved.Remove(member.Name);
                    Diagnostics.StuckLog.Trace($"compañeros: {member.Name} repuesto");
                    continue;
                }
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
            UltimoRefugio.Ui.Notices.Good($"{member.Name} ({member.Skill}) se une al grupo.");
        }

        /// <summary>El compañero con cuerpo más cercano al jugador dentro del alcance, o nulo.</summary>
        public (Member Member, Ped Ped)? Nearest(Ped player, float reach)
        {
            (Member, Ped)? best = null;
            float bestDistance = reach;
            foreach (var pair in _peds)
            {
                if (!pair.Value.Exists() || pair.Value.IsDead) continue;
                float d = pair.Value.Position.DistanceTo(player.Position);
                if (d < bestDistance) { bestDistance = d; best = (pair.Key, pair.Value); }
            }
            return best;
        }

        /// <summary>Lo suelta del grupo y de la comunidad (deja libre su plaza) y lo manda lejos andando.</summary>
        public void Dismiss(Ped player, Member member)
        {
            _community.Dismiss(member);
            if (!_peds.TryGetValue(member, out var ped)) return;
            _peds.Remove(member);
            if (!ped.Exists()) return;
            Function.Call(Hash.REMOVE_PED_FROM_GROUP, ped);
            ped.Task.ClearAll();
            var away = ped.Position - player.Position;
            away.Z = 0f;
            if (away.Length() < 0.5f) away = player.ForwardVector;
            away.Normalize();
            var goal = ped.Position + away * 250f;
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, goal.X, goal.Y, goal.Z, 1f, -1, 1f, 0, 0f);
            ped.IsPersistent = true;
            _leaving.Add(ped);
        }

        /// <summary>Quien fue despedido se borra al estar lejos y fuera de vista (o tras un rato largo andando).</summary>
        public void TickLeaving(Ped player)
        {
            for (int i = _leaving.Count - 1; i >= 0; i--)
            {
                var ped = _leaving[i];
                if (!ped.Exists()) { _leaving.RemoveAt(i); continue; }
                if (ped.Position.DistanceTo(player.Position) > 120f && !ped.IsOnScreen)
                {
                    Diagnostics.Removals.Log("despedido", ped);
                    ped.Delete();
                    _leaving.RemoveAt(i);
                }
            }
        }

        public void Prune()
        {
            foreach (var pair in _peds.Where(p => !p.Value.Exists() || p.Value.IsDead).ToList())
            {
                if (pair.Value.Exists()) Leftovers.Keep(pair.Value);
                _peds.Remove(pair.Key);
                _community.Lose(pair.Key);
                UltimoRefugio.Ui.Notices.Warn($"{pair.Key.Name} ha muerto.");
            }
        }

        public void Clear()
        {
            foreach (var ped in _peds.Values.Where(p => p.Exists())) ped.Delete();
            _peds.Clear();
            foreach (var ped in _leaving.Where(p => p.Exists())) ped.Delete();
            _leaving.Clear();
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
