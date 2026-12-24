using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Busca dónde puede ponerse de pie un apunte del censo y le crea el cuerpo.</summary>
    internal sealed class Bodies
    {
        private readonly PedModels _models;

        public Bodies(PedModels models) => _models = models;

        /// <returns>Falso si ahora no puede: sin suelo cargado, en sitio seguro o a la vista.</returns>
        public bool TryFind(Sleeper sleeper, Ped player, Vector3? refuge, bool loading, float closest)
        {
            var at = sleeper.At;
            // Guardado con cuerpo: durante la carga vuelve donde estaba, se vea o no.
            if (loading && sleeper.Body != null) return Spawn.Ground(at, out _);
            if (sleeper.Placed)
            {
                if (!Spawn.Ground(at, out var ground) || System.Math.Abs(ground.Z - at.Z) > 4f) return false;
            }
            else
            {
                at = Anywhere(at, sleeper.Huddled);
                if (at == Vector3.Zero) return false;
            }
            if (refuge.HasValue && at.DistanceTo(refuge.Value) < SurvivalSettings.RefugeRadius || SafeZones.Contains(at))
                return false;
            // Estando fuera, nadie aparece dentro de un edificio.
            if (Scenario.Indoors.At(at) != 0 && !Scenario.Indoors.Is(player)) return false;
            if (at.DistanceTo(player.Position) < closest) return false;
            // Mirando hacia allí solo vale si algo lo tapa: así también hay gente en la calle de delante.
            if (!loading && !Spawn.Unseen(at, player.Position, closest, InfectedSettings.VisibleSpawn) && !Hidden(at))
                return false;
            sleeper.At = at;
            sleeper.Placed = true;
            return true;
        }

        private static bool Hidden(Vector3 at) => World.Raycast(GameplayCamera.Position,
            at + new Vector3(0f, 0f, 1f), IntersectFlags.Map).DidHit;

        public Ped Make(Sleeper sleeper)
        {
            if (sleeper.Body is SleeperBody body)
            {
                var saved = new Model(body.Model);
                if (saved.IsValid)
                {
                    // La posición guardada es la del centro del cuerpo; al crear se pide la de los pies.
                    if (saved.IsLoaded) return World.CreatePed(saved, sleeper.At - new Vector3(0f, 0f, 1f));
                    saved.Request();
                    return null;
                }
            }
            if (Spawn.Next(0, 100) < InfectedSettings.ZombieModelPercent)
            {
                var model = new Model(InfectedSettings.ZombieModel);
                // Sin esperar a que cargue: mientras tanto sale un peatón normal.
                UltimoRefugio.Diagnostics.Breadcrumb.Step("crear infectado en " + sleeper.At);
                if (model.IsValid && model.IsLoaded) return World.CreatePed(model, sleeper.At);
                model.Request();
            }
            return _models.Create(sleeper.At);
        }

        // Aceras, calzada, solares: cualquier sitio con suelo donde quepa alguien.
        private static Vector3 Anywhere(Vector3 near, bool huddled)
        {
            int roll = huddled ? 100 : Spawn.Next(0, 100);
            if (roll < 35 && Spawn.Road(near, out var road, out _) && road.DistanceTo2D(near) < 40f)
                return road + new Vector3(Spawn.Range(-7f, 7f), Spawn.Range(-7f, 7f), 0f);
            if (roll < 60)
            {
                var safe = World.GetSafeCoordForPed(near, false, 16);
                if (safe != Vector3.Zero) return safe;
            }
            // Suelo libre fuera de la malla, siempre que no sea el interior de un muro.
            if (Spawn.Ground(near, out var ground) && System.Math.Abs(ground.Z - near.Z) < 12f
                && !Function.Call<bool>(Hash.IS_POINT_OBSCURED_BY_A_MISSION_ENTITY, ground.X, ground.Y, ground.Z, 0.5f, 0.5f, 1.8f, 0))
                return ground;
            return World.GetSafeCoordForPed(near, false, 16);
        }
    }
}
