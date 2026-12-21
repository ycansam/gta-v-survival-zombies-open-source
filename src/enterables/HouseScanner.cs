using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Enterables
{
    /// <summary>Descubre casas por el camino: busca puertas de casa conocidas junto al jugador.</summary>
    internal sealed class HouseScanner
    {
        private readonly int[] _models;
        private int _next;

        public HouseScanner() => _models = System.Array.ConvertAll(EnterableSettings.HouseDoorModels, Game.GenerateHash);

        public void Update(Vector3 player, EnterableCatalog catalog)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EnterableSettings.ScanMs;
            foreach (int model in _models)
            {
                int handle = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, player.X, player.Y, player.Z,
                    EnterableSettings.ScanRadius, model, false, false, false);
                if (handle == 0) continue;
                var at = Function.Call<Vector3>(Hash.GET_ENTITY_COORDS, handle, true);
                if (Spawning.Spawn.Ground(new Vector3(at.X, at.Y, at.Z + 1f), out var ground)) at = ground;
                catalog.AddHouse(at);
            }
        }
    }
}
