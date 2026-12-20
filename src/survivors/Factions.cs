using GTA;

namespace UltimoRefugio.Survivors
{
    /// <summary>Bandos: infectados contra jugador y supervivientes.</summary>
    internal sealed class Factions
    {
        private RelationshipGroup _infected;
        private RelationshipGroup _survivors;
        private RelationshipGroup _hostiles;
        private RelationshipGroup _bandits;
        private RelationshipGroup _escort;
        private bool _ready, _calm;
        private readonly RelationshipGroup[] _rivals = new RelationshipGroup[2];

        /// <summary>Los dos bandos de las grandes fortalezas.</summary>
        public RelationshipGroup Rival(int side) { Ensure(); return _rivals[side]; }

        /// <summary>El jugador ha atacado a ese bando.</summary>
        public void Turn(int side) =>
            Rival(side).SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Hate, true);

        public RelationshipGroup Infected { get { Ensure(); return _infected; } }

        public RelationshipGroup Survivors { get { Ensure(); return _survivors; } }

        /// <summary>Supervivientes a los que el jugador ha agredido.</summary>
        public RelationshipGroup Hostiles { get { Ensure(); return _hostiles; } }

        public RelationshipGroup Bandits { get { Ensure(); return _bandits; } }

        /// <summary>Escolta y camioneros de los transportes: no reaccionan solos a los infectados; solo disparan a lo que se les asigna.</summary>
        public RelationshipGroup Escort { get { Ensure(); return _escort; } }

        /// <summary>Con el jugador dentro de un refugio su gente no abre fuego contra los infectados.</summary>
        public void Truce(bool calm)
        {
            Ensure();
            if (calm == _calm) return;
            _calm = calm;
            var feeling = calm ? Relationship.Neutral : Relationship.Hate;
            foreach (var group in new[] { _survivors, _rivals[0], _rivals[1] })
                _infected.SetRelationshipBetweenGroups(group, feeling, true);
        }

        private void Ensure()
        {
            if (_ready) return;
            var player = Game.Player.Character.RelationshipGroup;
            _infected = World.AddRelationshipGroup("UR_INFECTADOS");
            _survivors = World.AddRelationshipGroup("UR_SUPERVIVIENTES");
            _infected.SetRelationshipBetweenGroups(player, Relationship.Hate, true);
            _infected.SetRelationshipBetweenGroups(_survivors, Relationship.Hate, true);
            // Neutrales y no aliados: entre aliados el juego no deja pegar cuerpo a cuerpo.
            _survivors.SetRelationshipBetweenGroups(player, Relationship.Respect, false);
            player.SetRelationshipBetweenGroups(_survivors, Relationship.Neutral, false);
            _hostiles = World.AddRelationshipGroup("UR_HOSTILES");
            _hostiles.SetRelationshipBetweenGroups(player, Relationship.Hate, true);
            _infected.SetRelationshipBetweenGroups(_hostiles, Relationship.Hate, true);
            _bandits = World.AddRelationshipGroup("UR_BANDIDOS");
            _bandits.SetRelationshipBetweenGroups(player, Relationship.Hate, true);
            _bandits.SetRelationshipBetweenGroups(_survivors, Relationship.Hate, true);
            _infected.SetRelationshipBetweenGroups(_bandits, Relationship.Hate, true);
            _escort = World.AddRelationshipGroup("UR_ESCOLTA");
            _escort.SetRelationshipBetweenGroups(_infected, Relationship.Neutral, false);
            _infected.SetRelationshipBetweenGroups(_escort, Relationship.Hate, false);
            _escort.SetRelationshipBetweenGroups(player, Relationship.Respect, false);
            player.SetRelationshipBetweenGroups(_escort, Relationship.Neutral, false);
            _escort.SetRelationshipBetweenGroups(_survivors, Relationship.Respect, true);
            _bandits.SetRelationshipBetweenGroups(_escort, Relationship.Hate, true);
            for (int i = 0; i < 2; i++)
            {
                _rivals[i] = World.AddRelationshipGroup("UR_BANDO" + i);
                _rivals[i].SetRelationshipBetweenGroups(player, Relationship.Respect, false);
                player.SetRelationshipBetweenGroups(_rivals[i], Relationship.Neutral, false);
                _infected.SetRelationshipBetweenGroups(_rivals[i], Relationship.Hate, true);
                _bandits.SetRelationshipBetweenGroups(_rivals[i], Relationship.Hate, true);
            }
            _rivals[0].SetRelationshipBetweenGroups(_rivals[1], Relationship.Hate, true);
            _ready = true;
        }
    }
}
