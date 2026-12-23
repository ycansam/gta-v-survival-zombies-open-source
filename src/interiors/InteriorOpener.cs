using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Interiors
{
    /// <summary>
    /// Abre los interiores que el juego tiene desactivados o tapados en modo historia: comisarías de Sandy y Paleto y el
    /// laboratorio (datos de pastebin.com/raw/bmirNn39).
    /// </summary>
    internal static class InteriorOpener
    {
        private const float Near = 150f, Close = 30f;
        private const int StepMs = 2000;

        private sealed class Door
        {
            public readonly int Model;
            public readonly Vector3 At;
            public Door(int model, float x, float y, float z) { Model = model; At = new Vector3(x, y, z); }
        }

        private sealed class Site
        {
            public string Id, Cap;
            public Vector3 At;
            public Door[] Doors;
        }

        private static readonly Site[] Sites =
        {
            new Site
            {
                Id = "comisaria_sandy", At = new Vector3(1854.254f, 3686.739f, 33.267f), Cap = "sheriff_cap",
                Doors = new[] { new Door(-1765048490, 1855.685f, 3683.93f, 34.593f) },
            },
            new Site
            {
                Id = "comisaria_paleto", At = new Vector3(-444.891f, 6013.587f, 30.716f), Cap = "cs1_16_sheriff_cap",
                Doors = new[] { new Door(-1501157055, -444.4985f, 6017.06f, 31.866f), new Door(-1501157055, -442.66f, 6015.222f, 31.866f) },
            },
            new Site
            {
                Id = "laboratorio", At = new Vector3(3522.845f, 3707.965f, 19.992f),
                Doors = new[] { new Door(-1081024910, 3620.843f, 3751.527f, 27.69f), new Door(-1081024910, 3627.713f, 3746.716f, 27.69f) },
            },
        };

        private static readonly HashSet<string> Traced = new HashSet<string>();
        private static int _next;

        /// <summary>Activa el interior que haya en ese punto, si lo hay.</summary>
        public static void Open(Vector3 at)
        {
            int handle = Indoors.At(at);
            if (handle == 0) return;
            Function.Call(Hash.DISABLE_INTERIOR, handle, false);
            Function.Call(Hash.CAP_INTERIOR, handle, false);
        }

        public static void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + StepMs;
            var at = player.Position;
            foreach (var site in Sites)
            {
                float distance = site.At.DistanceTo2D(at);
                if (distance > Near) continue;
                Open(site.At);
                if (site.Cap != null) Function.Call(Hash.REMOVE_IPL, site.Cap);
                foreach (var door in site.Doors)
                    Function.Call(Hash.SET_LOCKED_UNSTREAMED_IN_DOOR_OF_TYPE, door.Model, door.At.X, door.At.Y, door.At.Z, false, 0f, 0f, 0f);
                Trace(site, distance);
            }
        }

        // Una vez por sitio: en cuanto carga o, ya al lado, aunque no haya cargado.
        private static void Trace(Site site, float distance)
        {
            if (Traced.Contains(site.Id)) return;
            int handle = Indoors.At(site.At);
            bool ready = handle != 0 && Function.Call<bool>(Hash.IS_INTERIOR_READY, handle);
            if (!ready && distance > Close) return;
            Traced.Add(site.Id);
            Diagnostics.StuckLog.Trace($"[interiores] abierto {site.Id} listo={(ready ? "sí" : "no")}");
        }
    }
}
