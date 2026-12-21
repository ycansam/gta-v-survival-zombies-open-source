using GTA;
using GTA.Native;

namespace UltimoRefugio.Companion
{
    /// <summary>Lo que hace el jugador ahora, leído una vez por decisión.</summary>
    internal struct DogContext
    {
        private const int HurtPercent = 35;

        public bool DogRides, InVehicle, Hurt, Stealth, Fighting, Fleeing, HasTarget;

        public static DogContext Read(Ped player, bool hasTarget)
        {
            var c = new DogContext { HasTarget = hasTarget, InVehicle = player.IsInVehicle() };
            if (c.InVehicle) return c;
            // La vida del personaje tiene un suelo (`Wardrobe.Floor`: no se muere por debajo, y en modo inmortal se queda ahí):
            // sin descontarlo, el perro se creía siempre herido y nunca atacaba.
            int floor = UltimoRefugio.Character.Wardrobe.Floor;
            c.Hurt = (player.Health - floor) * 100 < System.Math.Max(1, player.MaxHealth - floor) * HurtPercent;
            c.Stealth = Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, player);
            c.Fighting = player.IsShooting || Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING, Game.Player)
                || Function.Call<bool>(Hash.IS_PED_IN_MELEE_COMBAT, player);
            c.Fleeing = player.IsSprinting && !c.Fighting;
            return c;
        }
    }
}
