using GTA;
using GTA.Native;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Companion
{
    /// <summary>Que nadie ataque ni vea al perro: invencible, no apuntable y en su propio grupo de relación.</summary>
    internal sealed class DogSafety
    {
        private const string GroupName = "UR_PERRO";
        private const int RefreshMs = 2000;
        private static readonly string[] OwnGroups =
            { "UR_INFECTADOS", "UR_SUPERVIVIENTES", "UR_HOSTILES", "UR_BANDIDOS", "UR_ESCOLTA", "UR_BANDO0", "UR_BANDO1" };
        private static readonly string[] GameGroups =
        {
            "PLAYER", "CIVMALE", "CIVFEMALE", "COP", "SECURITY_GUARD", "ARMY", "MEDIC", "FIREMAN", "DEALER", "PRISONER",
            "GANG_1", "GANG_2", "GANG_9", "GANG_10", "AMBIENT_GANG_LOST", "AMBIENT_GANG_MEXICAN", "AMBIENT_GANG_FAMILY",
            "AMBIENT_GANG_BALLAS", "AMBIENT_GANG_MARABUNTE", "AMBIENT_GANG_CULT", "AMBIENT_GANG_SALVA",
            "AMBIENT_GANG_WEICHENG", "AMBIENT_GANG_HILLBILLY", "AGGRESSIVE_INVESTIGATE", "DEER", "COUGAR", "WILD_ANIMAL"
        };
        private readonly Factions _factions;
        private RelationshipGroup _group;
        private bool _ready;
        private int _nextAt;

        public DogSafety(Factions factions) { _factions = factions; }

        public RelationshipGroup Group { get { Ensure(); return _group; } }

        /// <summary>Se aplica al crearlo y se repite de vez en cuando por si otro sistema lo toca.</summary>
        public void Apply(Ped dog, bool force)
        {
            if (!force && Game.GameTime < _nextAt) return;
            _nextAt = Game.GameTime + RefreshMs;
            Ensure();
            dog.IsPersistent = true;
            dog.IsInvincible = true;
            dog.RelationshipGroup = _group;
            Function.Call(Hash.SET_ENTITY_PROOFS, dog, true, true, true, true, true, true, true, true);
            Function.Call(Hash.SET_PED_CAN_RAGDOLL, dog, false);
            Function.Call(Hash.SET_PED_CAN_BE_TARGETTED, dog, false);
            Function.Call(Hash.SET_PED_CAN_BE_TARGETTED_BY_PLAYER, dog, Game.Player, false);
            Function.Call(Hash.SET_ENTITY_IS_TARGET_PRIORITY, dog, false, 0f);
            dog.BlockPermanentEvents = true;
            Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, dog, true);
            Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, dog, 0, false);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, dog, 46, true);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, dog, 5, true);
        }

        private void Ensure()
        {
            if (_ready) return;
            // Tocar los grupos del mod fuerza a crearlos antes de relacionarlos.
            var infected = _factions.Infected;
            var survivors = _factions.Survivors;
            _group = World.AddRelationshipGroup(GroupName);
            int dog = Game.GenerateHash(GroupName);
            Relate(dog, Game.GenerateHash("PLAYER"), 0);
            foreach (var name in OwnGroups) Relate(dog, Game.GenerateHash(name), 1);
            foreach (var name in GameGroups)
                if (name != "PLAYER") Relate(dog, Game.GenerateHash(name), 1);
            _ready = true;
        }

        // Nivel 0 compañero, 1 respeto; en los dos sentidos.
        private static void Relate(int dog, int other, int level)
        {
            Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, level, dog, other);
            Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, level, other, dog);
        }
    }
}
