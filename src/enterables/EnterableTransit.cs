using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Enterables
{
    /// <summary>
    /// Pasa de la puerta al interior y vuelve, con fundido. Primero busca el interior real tras la puerta (puntos con interior a 2,5 a 6 m);
    /// si no lo hay, usa el interior propio del catálogo o uno prestado del modo historia.
    /// </summary>
    internal sealed class EnterableTransit
    {
        private readonly IplLoader _ipls;
        private float _heading;
        private int _pinned;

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
                player.IsPositionFrozen = false;
                player.Position = state.Back;
                Unpin();
                state.Unavailable.Add(site.Id);
                Notification.Show("No se puede entrar: el sitio no está disponible.");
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
            player.Position = to;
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
        }

        private bool Resolve(Ped player, EnterableSite site)
        {
            var door = site.Door;
            if (float.IsNaN(door.Z)) door = new Vector3(door.X, door.Y, player.Position.Z);
            if (site.Interior == null && Probe(door, out var behind) && Settle(player, behind)) return true;
            var candidates = site.Interior != null ? new[] { site.Interior }
                : InteriorCatalog.Story;
            int start = site.Interior != null ? 0 : Math.Abs(site.Id.GetHashCode()) % candidates.Length;
            for (int k = 0; k < candidates.Length; k++)
            {
                var def = candidates[(start + k) % candidates.Length];
                if (TryInterior(player, def)) return true;
            }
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
            for (int i = 0; i < tries.Count; i++)
            {
                var at = tries[i];
                int interior = Indoors.At(at);
                if (interior == 0) continue;
                Function.Call(Hash.PIN_INTERIOR_IN_MEMORY, interior);
                _pinned = interior;
                int give = Game.GameTime + EnterableSettings.LoadMs;
                while (Game.GameTime < give && !Function.Call<bool>(Hash.IS_INTERIOR_READY, interior)) Script.Wait(50);
                if (Settle(player, at))
                {
                    if (i < rooms) Diagnostics.StuckLog.Trace($"[sitios] suelo de habitacion id={def.Id} en ({at.X:0},{at.Y:0},{at.Z:0})");
                    return true;
                }
                Unpin();
            }
            return false;
        }

        // Puntos con interior a 2,5, 4 y 6 m de la puerta, en 16 direcciones.
        internal static bool Probe(Vector3 door, out Vector3 inside)
        {
            float z = (Spawn.Ground(door, out var ground) ? ground.Z : door.Z) + 0.6f;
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
