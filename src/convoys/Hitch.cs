using GTA;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>Vigila que el camión no pierda el remolque.</summary>
    internal sealed class Hitch
    {
        private const float Close = 8f, Unnoticed = 120f;

        public int Lost { get; private set; }
        public bool Loose { get; private set; }

        public void Update(Vehicle truck, Vehicle trailer)
        {
            if (trailer == null || !trailer.Exists() || !truck.Exists()) return;
            if (Function.Call<bool>(Hash.IS_VEHICLE_ATTACHED_TO_TRAILER, truck))
            {
                Loose = false;
                return;
            }
            if (!Loose) Lost++;
            Loose = true;
            if (trailer.Position.DistanceTo(truck.Position - truck.ForwardVector * 6f) > Close)
            {
                // Solo se recoloca sin que nadie lo vea.
                if (trailer.IsOnScreen || trailer.Position.DistanceTo(Game.Player.Character.Position) < Unnoticed) return;
                trailer.Position = truck.Position - truck.ForwardVector * 9f;
                trailer.Heading = truck.Heading;
                trailer.PlaceOnGround();
            }
            Function.Call(Hash.ATTACH_VEHICLE_TO_TRAILER, truck, trailer, 1f);
        }
    }
}
