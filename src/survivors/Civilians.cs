using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Survivors
{
    /// <summary>Ante el peligro unos huyen, otros solo pelean si se les echan encima y otros salen a por él.</summary>
    internal sealed class Civilians
    {
        private enum Temper { Flees, Wary, Defends }

        private const float Near = 12f, HomeGuard = 30f, Cornered = 4f, AreaRadius = 10f, CampReach = 25f;
        private const int FleeMs = 8000, FightMs = 10000;

        private readonly Dictionary<int, int> _busyUntil = new Dictionary<int, int>();
        private readonly Dictionary<int, (Ped Ped, int Until)> _grudges = new Dictionary<int, (Ped, int)>();
        private RelationshipGroup _hostile;
        private List<Vector3> _camps = new List<Vector3>();

        /// <param name="settled">Gente de sitio fijo: no huye, se defiende.</param>
        public void Update(IEnumerable<Ped> wanderers, IEnumerable<Ped> settled, IEnumerable<Ped> infected,
            RelationshipGroup peaceful, RelationshipGroup hostile, IEnumerable<Vector3> camps)
        {
            _camps = camps.ToList();
            Forgive(peaceful);
            _hostile = hostile;
            var threats = infected.Where(p => p.Exists() && !p.IsDead).Select(p => (Ped: p, At: p.Position)).ToList();
            foreach (var ped in wanderers) React(ped, TemperOf(ped), threats, peaceful);
            foreach (var ped in settled) React(ped, Temper.Defends, threats, peaceful);
        }

        /// <summary>Verdadero si por carácter planta cara al peligro en lugar de huir.</summary>
        public static bool Fights(Ped ped) => TemperOf(ped) != Temper.Flees;

        // Fijo para cada persona: el mismo vuelve a reaccionar igual.
        private static Temper TemperOf(Ped ped)
        {
            uint roll = unchecked((uint)ped.Handle * 2654435761u >> 16) % 100;
            return roll < 25 ? Temper.Flees : roll < 50 ? Temper.Wary : Temper.Defends;
        }

        private void React(Ped ped, Temper temper, List<(Ped Ped, Vector3 At)> threats, RelationshipGroup peaceful)
        {
            // En alarma contra el jugador manda el puesto, no el carácter.
            if (!ped.Exists() || ped.IsDead || ped.IsInVehicle() || ped.RelationshipGroup != peaceful) return;
            // Sin esto el jugador no puede golpear a quien tiene de su parte.
            Function.Call(Hash.SET_CAN_ATTACK_FRIENDLY, ped, true, false);
            var player = Game.Player.Character;
            bool byPlayer = Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, ped, player, true);
            bool attacked = Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ANY_PED, ped);
            if (attacked) Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, ped);

            if (_busyUntil.TryGetValue(ped.Handle, out int until))
            {
                if (Game.GameTime < until) return;
                _busyUntil.Remove(ped.Handle);
                Resume(ped);
            }
            var camp = CampOf(ped);
            if (camp.HasValue)
            {
                // Pelean sin salir del cerco.
                var c = camp.Value;
                Function.Call(Hash.SET_PED_SPHERE_DEFENSIVE_AREA, ped, c.X, c.Y, c.Z, 11f, false, false);
                Function.Call(Hash.SET_PED_COMBAT_MOVEMENT, ped, 1);
                if (temper == Temper.Wary) temper = Temper.Defends;
            }
            // Sin esto el juego los lanza a pelear en cuanto ven a un infectado.
            ped.BlockPermanentEvents = true;

            bool home = SafeZones.Contains(ped.Position);
            float alert = temper == Temper.Wary ? Cornered : temper == Temper.Defends && home ? HomeGuard : Near;
            var here = ped.Position;
            float reach = alert * alert;
            var intruder = threats.FirstOrDefault(t => (t.At - here).LengthSquared() < reach).Ped;

            if (temper == Temper.Flees)
            {
                var threat = intruder ?? (attacked ? Game.Player.Character : null);
                if (threat == null) return;
                ped.Task.ClearAll();
                // Quien vive en un campamento no sale de él: se mete hacia dentro.
                if (!TakeCover(ped, threat)) Function.Call(Hash.TASK_SMART_FLEE_PED, ped, threat, 60f, FleeMs, false, false);
                _busyUntil[ped.Handle] = Game.GameTime + FleeMs;
            }
            else if (attacked || intruder != null)
            {
                ped.BlockPermanentEvents = false;
                ped.Task.ClearAll();
                if (byPlayer)
                {
                    ped.RelationshipGroup = _hostile;
                    ped.Task.FightAgainst(player);
                    _grudges[ped.Handle] = (ped, Game.GameTime + FightMs);
                }
                else Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, ped, alert * 1.5f, 0);
                _busyUntil[ped.Handle] = Game.GameTime + FightMs;
            }
        }

        private Vector3? CampOf(Ped ped) => _camps.Where(c => c.DistanceTo2D(ped.Position) < CampReach)
            .OrderBy(c => c.DistanceTo2D(ped.Position)).Cast<Vector3?>().FirstOrDefault();

        private bool TakeCover(Ped ped, Ped threat)
        {
            // Nadie huye fuera del refugio: corre hacia dentro.
            var camp = CampOf(ped) ?? SafeZones.CenterOf(ped.Position);
            if (!camp.HasValue) return false;
            // Al lado del centro contrario a lo que le asusta.
            var away = camp.Value - threat.Position;
            away.Z = 0f;
            away.Normalize();
            var to = camp.Value + away * 4f;
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, to.X, to.Y, camp.Value.Z, 3f, FleeMs, 1.5f, 0, 0f);
            return true;
        }

        // Pasado el enfado vuelven a su bando.
        private void Forgive(RelationshipGroup peaceful)
        {
            foreach (var pair in _grudges.Where(g => Game.GameTime >= g.Value.Until).ToList())
            {
                var ped = pair.Value.Ped;
                if (ped.Exists() && !ped.IsDead) ped.RelationshipGroup = peaceful;
                _grudges.Remove(pair.Key);
            }
        }

        private void Resume(Ped ped)
        {
            ped.Task.ClearAll();
            var at = CampOf(ped) ?? ped.Position;
            Function.Call(Hash.TASK_WANDER_IN_AREA, ped, at.X, at.Y, at.Z, AreaRadius, 2f, 4f);
        }
    }
}
