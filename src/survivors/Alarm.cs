using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;

namespace UltimoRefugio.Survivors
{
    /// <summary>Si el jugador agrede a un puesto, lo persiguen hasta que les dé esquinazo.</summary>
    internal sealed class Alarm
    {
        private const float Sight = 110f, Witness = 100f;
        private const int CalmMs = 15000, FirstCalmMs = 35000, ReportMs = 8000;

        private readonly Outposts _outposts;
        private readonly Factions _factions;
        private readonly Community _community;
        private readonly HashSet<int> _angry = new HashSet<int>();
        private readonly HashSet<int> _stolen = new HashSet<int>();
        private int _calmAt;
        private readonly Dictionary<int, int> _reported = new Dictionary<int, int>();
        private bool _military;

        /// <summary>Estrellas de búsqueda mientras el ejército te ataca.</summary>
        public int Stars => Active && _military ? 2 : 0;

        public Alarm(Outposts outposts, Factions factions, Community community)
        {
            _outposts = outposts;
            _factions = factions;
            _community = community;
        }

        public bool Active { get; private set; }

        public string Banner => !Active ? null : _military ? "PERSEGUIDO POR EL EJÉRCITO" : "EL CAMPAMENTO TE ATACA";

        public void Update(Ped player, bool drivingArmy)
        {
            // Cada vehículo robado dispara la alarma una vez; luego ya se puede dar esquinazo.
            if (drivingArmy && _stolen.Add(player.CurrentVehicle.Handle)) Provoke(player, true);
            foreach (var ped in _outposts.Members.ToList())
                if (ped.Exists() && HurtBy(ped, player)) Provoke(player, true);
            HurtCivilians(player);
            if (!Active) return;

            var hunters = _outposts.Members.Where(p => p.Exists() && !p.IsDead && p.Position.DistanceTo(player.Position) < Sight).ToList();
            foreach (var ped in hunters) Turn(ped, player);
            if (hunters.Count > 0) _calmAt = Game.GameTime + CalmMs;
            if (Game.GameTime >= _calmAt)
            {
                UltimoRefugio.Ui.Notices.Good("Les has dado esquinazo.");
                Calm();
                return;
            }
        }

        // Cualquier persona cuenta, también las de las fortalezas. La marca de daño no se borra: con ella reacciona cada uno.
        private void HurtCivilians(Ped player)
        {
            foreach (var ped in World.GetNearbyPeds(player, Witness))
            {
                var group = ped.RelationshipGroup;
                if (!ped.Exists() || !ped.IsHuman || group == _factions.Infected || group == _factions.Bandits
                    || group == _factions.Hostiles
                    || !Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, ped, player, true)) continue;
                if (_reported.TryGetValue(ped.Handle, out int at) && (ped.IsDead || Game.GameTime - at < ReportMs)) continue;
                _reported[ped.Handle] = Game.GameTime;
                Provoke(player, true);
            }
        }

        public void Calm()
        {
            foreach (var ped in _outposts.Members.Where(p => p.Exists() && !p.IsDead && _angry.Contains(p.Handle)))
            {
                ped.RelationshipGroup = _factions.Survivors;
                ped.Task.ClearAll();
                ped.Task.GuardCurrentPosition();
            }
            _angry.Clear();
            _military = false;
            Active = false;
        }

        private static bool HurtBy(Ped ped, Ped player)
        {
            var vehicle = player.CurrentVehicle;
            bool hurt = Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, ped, player, true)
                || vehicle != null && Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, ped, vehicle, true);
            if (hurt) Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, ped);
            return hurt;
        }

        private void Provoke(Ped player, bool military)
        {
            _calmAt = System.Math.Max(_calmAt, Game.GameTime + (Active ? CalmMs : FirstCalmMs));
            if (!Active)
            {
                Active = true;
                _community.Cheer(-10);
                UltimoRefugio.Ui.Notices.Warn("Has agredido o robado a los tuyos: ahora van a por ti.");
            }
            _military = _military && Active || military;
        }

        private void Turn(Ped ped, Ped player)
        {
            if (!_angry.Add(ped.Handle)) return;
            ped.RelationshipGroup = _factions.Hostiles;
            ped.Task.ClearAll();
            ped.Task.FightAgainst(player);
        }

    }
}
