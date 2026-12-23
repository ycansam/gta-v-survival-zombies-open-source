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
            quota = DensitySettings.Increased(quota);
            foreach (var ped in World.GetNearbyPeds(player, InfectedSettings.DespawnRadius))
            {
                // Los personajes de misión y los del mod son persistentes: se respetan.
                if (!ped.IsHuman || ped.IsDead || ped.IsPersistent || ped.IsInVehicle()) continue;
                bool room = Pools.HordeRoom && _horde.Active(player, player.Position) < quota;
                bool safe = safeZone.HasValue && ped.Position.DistanceTo(safeZone.Value) < SurvivalSettings.RefugeRadius
                    || SafeZones.Contains(ped.Position);
                bool visible = ped.IsOnScreen || ped.Position.DistanceTo(player.Position) < 25f;
                if (safe)
                {
                    if (visible) continue;
                    Diagnostics.Removals.Log("civil-zona-segura", ped);
                    ped.Delete();
                }
                // A la vista entra en la horda aunque no quede cupo: no crea personajes.
                else if (room || visible) _horde.Add(ped);
                else
                {
                    Diagnostics.Removals.Log("civil-sin-cupo", ped);
                    ped.Delete();
                }
            }
        }
    }
}
