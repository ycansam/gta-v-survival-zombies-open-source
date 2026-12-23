using System.Linq;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Camps
{
    /// <summary>Cama alquilada: se paga y no se duerme con hostiles cerca.</summary>
    internal sealed class BedSpot : IRestSpot
    {
        public const int Cost = 4;
        private const float StayWithin = 1.5f;
        private const float Safe = 30f;

        private readonly Vector3 _spot;

        public BedSpot(Vector3 spot) => _spot = spot;

        public int Price => Cost;

        public string Label => "Acostándote";

        public string Refusal(Ped player)
        {
            bool danger = player.IsInCombat || World.GetNearbyPeds(player, Safe).Any(p =>
                p.Exists() && !p.IsDead && p.GetRelationshipWithPed(player) == Relationship.Hate);
            return danger ? "Con peligro cerca no se duerme." : null;
        }

        public string Interruption(Ped player) =>
            player.Position.DistanceTo(_spot) > StayWithin ? "Te levantas sin dormir." : null;
    }
}
