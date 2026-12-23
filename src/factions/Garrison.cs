using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Saves.Roster;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Rivals
{
    /// <summary>La gente de una fortaleza: guardias en el perímetro y vecinos dentro.</summary>
    internal sealed class Garrison
    {
        private static readonly string[] ArmyModels = { "s_m_y_marine_01", "s_m_y_marine_03", "s_m_y_blackops_02" };
        private static readonly string[] FreeModels = { "g_m_y_lost_01", "g_m_y_lost_02", "g_m_y_lost_03", "g_f_y_lost_01", "a_m_m_hillbilly_01" };
        private static readonly WeaponHash[] ArmyGuns = { WeaponHash.CarbineRifle, WeaponHash.SpecialCarbine, WeaponHash.MG };
        private static readonly WeaponHash[] FreeGuns = { WeaponHash.AssaultRifle, WeaponHash.PumpShotgun, WeaponHash.SawnOffShotgun, WeaponHash.MicroSMG };

        private readonly StrongholdSettings.Stronghold _home;
        private readonly List<Ped> _people = new List<Ped>();

        public Garrison(StrongholdSettings.Stronghold home) => _home = home;

        // Dónde estaba cada uno al guardar o al alejarse; la armadura distingue al guardia del vecino.
        private List<ActorRecord> _saved = new List<ActorRecord>();

        public GroupRecord Capture()
        {
            var record = new GroupRecord(Name);
            if (_people.Count == 0) record.Actors.AddRange(_saved);
            else record.Actors.AddRange(_people.Where(p => p.Exists() && !p.IsDead).Select(p =>
            {
                var actor = Actors.Capture(p);
                actor.Group = actor.Armor > 0 ? 1 : 0;
                return actor;
            }));
            return record;
        }

        public void Restore(List<ActorRecord> saved) => _saved = saved;

        private void PutBack(RelationshipGroup group)
        {
            foreach (var actor in _saved)
            {
                var point = Actors.At(actor) - new Vector3(0f, 0f, 1f);
                var ped = Recruit(point, group, actor.Group == 1);
                if (ped == null) continue;
                Actors.Restore(ped, actor);
                ped.Heading = actor.Heading;
                _people.Add(ped);
                if (actor.Group == 1) Stationed.Hold(ped);
                else Function.Call(Hash.TASK_WANDER_IN_AREA, ped, _home.Center.X, _home.Center.Y, point.Z,
                    StrongholdSettings.Radius * 0.75f, 2f, 4f);
            }
            Diagnostics.StuckLog.Trace($"bandos: {Name} repuesto con {_people.Count}/{_saved.Count}");
            if (_people.Count > 0) _saved = new List<ActorRecord>();
        }

        public Vector3 Center => _home.Center;
        public string Name => _home.Name;
        public IEnumerable<Ped> People => _people.Where(p => p.Exists());
        /// <summary>Los que han caído no vuelven en esta partida.</summary>
        public int Losses { get; set; }
        public int Fallen => Losses + _people.Count(p => !p.Exists() || p.IsDead);

        public void Update(Ped player, RelationshipGroup group)
        {
            float distance = _home.Center.DistanceTo(player.Position);
            if (_people.Count == 0 && distance < StrongholdSettings.Show) Populate(group);
            else if (_people.Count > 0 && distance > StrongholdSettings.Forget) Dismiss();
        }

        public Ped Recruit(Vector3 point, RelationshipGroup group, bool armed)
        {
            var models = _home.Army ? ArmyModels : FreeModels;
            var model = new Model(models[Spawn.Next(0, models.Length)]);
            if (!Pools.PedRoom || !model.IsValid || !model.Request(500)) return null;
            var ped = World.CreatePed(model, point);
            model.MarkAsNoLongerNeeded();
            if (ped == null) return null;
            Pools.AddPed();
            ped.IsPersistent = true;
            ped.RelationshipGroup = group;
            if (armed)
            {
                var guns = _home.Army ? ArmyGuns : FreeGuns;
                Arsenal.Give(ped, guns[Spawn.Next(0, guns.Length)], 600, true);
                ped.Armor = 100;
                Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
                UltimoRefugio.Survivors.Tactics.Lively(ped);
                Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
                Function.Call(Hash.SET_PED_SEEING_RANGE, ped, 90f);
            }
            else
            {
                Arsenal.Civilian(ped, false);
                // Sin el pánico del juego, que los echaría fuera del muro.
                Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
            }
            return ped;
        }

        public void Dismiss()
        {
            Losses = System.Math.Min(Fallen, StrongholdSettings.Guards + StrongholdSettings.Residents);
            _saved = Capture().Actors;
            foreach (var ped in People) ped.Delete();
            _people.Clear();
        }

        private void Populate(RelationshipGroup group)
        {
            if (_saved.Count > 0) { PutBack(group); return; }
            int total = StrongholdSettings.Guards + StrongholdSettings.Residents - Losses;
            for (int i = 0; i < total; i++)
            {
                bool guard = i < StrongholdSettings.Guards;
                double angle = i * System.Math.PI * 2 / StrongholdSettings.Guards;
                float distance = guard ? StrongholdSettings.Radius * 0.86f : Spawn.Range(8f, StrongholdSettings.Radius * 0.4f);
                var near = _home.Center + new Vector3((float)System.Math.Cos(angle), (float)System.Math.Sin(angle), 0f) * distance;
                if (!Spawn.Ground(_home.Center, out var middle) || !Placement.Near(middle, near, out var point)
                    || point.DistanceTo(Game.Player.Character.Position) < 8f) continue;
                var ped = Recruit(point, group, guard);
                if (ped == null) continue;
                _people.Add(ped);
                // Cada guardia en su tramo, mirando hacia fuera; los vecinos, por todo el recinto.
                if (guard)
                {
                    ped.Heading = (float)(angle * 180.0 / System.Math.PI) - 90f;
                    Stationed.Hold(ped);
                }
                else Function.Call(Hash.TASK_WANDER_IN_AREA, ped, _home.Center.X, _home.Center.Y, point.Z,
                    StrongholdSettings.Radius * 0.75f, 2f, 4f);
            }
        }
    }
}
