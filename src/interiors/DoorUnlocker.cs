using GTA;
using GTA.Native;

namespace UltimoRefugio.Interiors
{
    /// <summary>Las puertas que el juego tiene cerradas se abren al llegar a ellas.</summary>
    internal static class DoorUnlocker
    {
        private const ulong FindDoor = 0x589F80B325CC82C5UL, SetDoorState = 0x6BAB9442830C7F53UL;
        private const float Reach = 4f;

        public static void Update(Ped player)
        {
            foreach (var prop in World.GetNearbyProps(player.Position, Reach))
            {
                var at = prop.Position;
                var door = new OutputArgument();
                if (Function.Call<bool>((Hash)FindDoor, at.X, at.Y, at.Z, prop.Model.Hash, door))
                    Function.Call((Hash)SetDoorState, door.GetResult<int>(), 0, false, true);
            }
        }
    }
}
