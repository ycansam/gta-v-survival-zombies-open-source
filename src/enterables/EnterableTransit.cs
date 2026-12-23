using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Interiors;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Enterables
{
    /// <summary>
    /// Pasa de la puerta al interior y vuelve, con fundido. Usa el destino del sitio (SiteInteriors) o su interior propio del catálogo
    /// y, si no vale, uno prestado del mismo tipo (SubstituteInteriors). Cada destino se comprueba (InteriorCheck); si ninguno vale, se vuelve a la puerta.
    /// </summary>
    internal sealed class EnterableTransit
    {
        private readonly IplLoader _ipls;
        private float _heading;
        private int _pinned;

        /// <summary>El último interior usado está lejos de la puerta (más de 60 m en planta).</summary>
        public bool LastBorrowed { get; private set; }

        public static bool Borrowed(InteriorDef def, Vector3 door) => def.Center.DistanceTo2D(door) > 60f;

        private readonly EnterableRooms _rooms;

        public EnterableTransit(IplLoader ipls, EnterableRooms rooms) { _ipls = ipls; _rooms = rooms; }

        public bool Enter(Ped player, EnterableSite site, EnterableState state)
        {
            state.Back = player.Position;
            _heading = player.Heading;
            Screen.FadeOut(EnterableSettings.FadeMs);
            Script.Wait(EnterableSettings.FadeMs);
            bool ok = Resolve(player, site);
            if (!ok)
            {
                Unpin();
                InteriorCheck.Land(player, state.Back, EnterableSettings.LoadMs);
                state.Unavailable.Add(site.Id);
                UltimoRefugio.Ui.Notices.Fail("No se puede entrar: el sitio no está disponible.");
            }
            Screen.FadeIn(EnterableSettings.FadeMs);
            return ok;
        }

        // Último recurso si no hay vuelta, puerta ni calle cargada (plaza Legion).
        private static readonly Vector3 Fallback = new Vector3(195f, -934f, 30.7f);

        /// <summary>Saca al jugador del interior: vuelta guardada, si no la puerta del sitio, si no calle o suelo cercano. Nunca lo deja dentro.</summary>
        public bool Exit(Ped player, EnterableState state, Action left, Vector3 door)
        {
            var to = state.Back;
            if (to == Vector3.Zero && !float.IsNaN(door.Z) && door != Vector3.Zero) to = door;
            if (to == Vector3.Zero && !Spawn.Road(player.Position, out to, out _heading) && !Spawn.Ground(player.Position, out to)) to = Fallback;
            Screen.FadeOut(EnterableSettings.FadeMs);
            Script.Wait(EnterableSettings.FadeMs);
            Unpin();
            InteriorCheck.Land(player, to, EnterableSettings.LoadMs);
            player.Heading = _heading;
            left();
            Script.Wait(300);
            Screen.FadeIn(EnterableSettings.FadeMs);
            return true;
        }

        public void Unpin()
        {
            if (_pinned != 0) Function.Call(Hash.UNPIN_INTERIOR, _pinned);
            _pinned = 0;
            _ipls.Release();
        }

        private bool Resolve(Ped player, EnterableSite site)
        {
            var door = site.Door;
            if (float.IsNaN(door.Z)) door = new Vector3(door.X, door.Y, player.Position.Z);
            var own = site.Destination ?? site.Interior;
            if (own != null && TryInterior(player, own)) { LastBorrowed = Borrowed(own, door); return true; }
            foreach (var def in SubstituteInteriors.For(site.Place, door))
            {
                if (!TryInterior(player, def)) continue;
                LastBorrowed = Borrowed(def, door);
                Diagnostics.StuckLog.Trace($"[sitios] interior prestado {def.Id} para {site.Id}");
                return true;
            }
            Diagnostics.StuckLog.Trace($"[sitios] ningun interior valido para {site.Id}: de vuelta a la puerta");
            return false;
        }

        private bool TryInterior(Ped player, InteriorDef def)
        {
            _ipls.Require(def);
            Script.Wait(250);
            // El centro del IPL no siempre cae a la altura de un interior: se prueban alturas cercanas.
            var tries = _rooms.FloorPoints(def);
            int rooms = tries.Count;
            foreach (float dz in new[] { 0f, -3f, 3f, -6f, 6f, -9f, 9f, -12f, 12f })
                tries.Add(def.Center + new Vector3(0f, 0f, dz));
            if (def.Landing.HasValue) { tries.Insert(0, def.Landing.Value); rooms++; }
            for (int i = 0; i < tries.Count; i++)
            {
                var at = tries[i];
                int interior = Indoors.At(at);
                if (interior == 0) continue;
                InteriorOpener.Open(at);
                Function.Call(Hash.PIN_INTERIOR_IN_MEMORY, interior);
                _pinned = interior;
                int give = Game.GameTime + EnterableSettings.LoadMs;
                while (Game.GameTime < give && !Function.Call<bool>(Hash.IS_INTERIOR_READY, interior)) Script.Wait(50);
                if (Settle(player, at) && InteriorCheck.Inside(player, at.Z))
                {
                    if (i < rooms) Diagnostics.StuckLog.Trace($"[sitios] suelo de habitacion id={def.Id} en ({at.X:0},{at.Y:0},{at.Z:0})");
                    return true;
                }
                Unpin();
            }
            _ipls.Release();
            return false;
        }

        // Puntos con interior a 2,5, 4 y 6 m de la puerta, en 16 direcciones.
        internal static bool Probe(Vector3 door, out Vector3 inside)
        {
            // Un suelo muy distinto de la puerta es un tejado o una marquesina: se usa la altura de la puerta.
            float z = (Spawn.Ground(door, out var ground) && Math.Abs(ground.Z - door.Z) < 2f ? ground.Z : door.Z) + 0.6f;
            foreach (float dist in new[] { 2.5f, 4f, 6f })
                for (int k = 0; k < 16; k++)
                {
                    double a = k * Math.PI / 8;
                    var p = new Vector3(door.X + (float)Math.Cos(a) * dist, door.Y + (float)Math.Sin(a) * dist, z);
                    if (Indoors.At(p) == 0) continue;
                    inside = p;
                    return true;
                }
            inside = Vector3.Zero;
            return false;
        }

        // Lo sujeta en el aire, baja por escalones hasta encontrar suelo con colisión cargada y lo posa encima.
        private static bool Settle(Ped player, Vector3 start)
        {
            player.IsPositionFrozen = true;
            int give = Game.GameTime + EnterableSettings.LoadMs;
            for (int step = 0; step < 10 && Game.GameTime < give; step++)
            {
                var at = start - new Vector3(0f, 0f, step * 1.25f);
                player.Position = at;
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
                Script.Wait(150);
                var hit = World.Raycast(at + new Vector3(0f, 0f, 0.5f), at - new Vector3(0f, 0f, 2.5f),
                    IntersectFlags.Map | IntersectFlags.Objects, player);
                if (!hit.DidHit) continue;
                player.Position = hit.HitPosition + new Vector3(0f, 0f, 1f);
                player.IsPositionFrozen = false;
                return true;
            }
            player.IsPositionFrozen = false;
            return false;
        }
    }
}
