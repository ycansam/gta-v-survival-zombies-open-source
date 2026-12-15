using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Ningún civil queda en pie: los peatones del juego se convierten o desaparecen.</summary>
    internal sealed class HordeSpawner
    {
        private readonly Horde _horde;

        public HordeSpawner(Horde horde) => _horde = horde;

        public void Convert(Ped player, int quota, Vector3? safeZone)
        {
            foreach (var ped in World.GetNearbyPeds(player, InfectedSettings.DespawnRadius))
            {
                // Los personajes de misión y los del mod son persistentes: se respetan.
                if (!ped.IsHuman || ped.IsDead || ped.IsPersistent || ped.IsInVehicle()) continue;
                bool room = Pools.HordeRoom && _horde.Active(player, player.Position) < quota;
                bool safe = safeZone.HasValue && ped.Position.DistanceTo(safeZone.Value) < SurvivalSettings.RefugeRadius
                    || SafeZones.Contains(ped.Position);
                if (!room || safe) ped.Delete();
                else _horde.Add(ped);
            }
        }
    }
}
