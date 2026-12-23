using System;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Enterables;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Interiors
{
    /// <summary>«Entrar aquí»: pasa de la calle al interior y vuelve al mismo sitio.</summary>
    internal sealed class Entrances
    {
        private const float Reach = 14f, Height = 15f, ExitReach = 2.5f;
        private const int FadeMs = 500, LoadMs = 3000;

        private readonly Action<InteriorSite> _entered;
        private readonly Action _left;
        private readonly Action<Ped, InteriorSite> _failed;
        private Vector3 _outside;
        private float _heading;
        private int _pinned;

        public Entrances(Action<InteriorSite> entered, Action left, Action<Ped, InteriorSite> failed)
        {
            _entered = entered;
            _left = left;
            _failed = failed;
        }

        public string Prompt(Ped player)
        {
            if (Leaving(player) != null) return "Pulsa ~INPUT_CONTEXT~ para salir";
            var site = Nearby(player);
            return site == null ? null : $"Pulsa ~INPUT_CONTEXT~ para entrar en {site.Name}";
        }

        public bool Use(Ped player)
        {
            if (Leaving(player) is InteriorSite inside) Exit(player, inside);
            else if (Nearby(player) is InteriorSite site) Enter(player, site);
            else return false;
            return true;
        }

        public void Clear()
        {
            if (_pinned != 0) Function.Call(Hash.UNPIN_INTERIOR, _pinned);
            _pinned = 0;
        }

        private static InteriorSite Nearby(Ped player) => player.IsInVehicle() || Indoors.Is(player) ? null
            : InteriorSites.All.FirstOrDefault(s => s.Inside.DistanceTo2D(player.Position) < Reach
                && Math.Abs(s.Inside.Z - player.Position.Z) < Height);

        private static InteriorSite Leaving(Ped player) => !Indoors.Is(player) ? null
            : InteriorSites.All.FirstOrDefault(s => s.Inside.DistanceTo(player.Position) < ExitReach);

        private void Enter(Ped player, InteriorSite site)
        {
            _outside = player.Position;
            _heading = player.Heading;
            GTA.UI.Screen.FadeOut(FadeMs);
            Script.Wait(FadeMs);
            foreach (var ipl in site.Ipls) Function.Call(Hash.REQUEST_IPL, ipl);
            Script.Wait(200);
            InteriorOpener.Open(site.Inside);
            _pinned = Indoors.At(site.Inside);
            bool inside = false;
            if (_pinned != 0)
            {
                Function.Call(Hash.REFRESH_INTERIOR, _pinned);
                Function.Call(Hash.PIN_INTERIOR_IN_MEMORY, _pinned);
                int give = Game.GameTime + LoadMs;
                while (Game.GameTime < give && !Function.Call<bool>(Hash.IS_INTERIOR_READY, _pinned)) Script.Wait(50);
                inside = Stand(player, site.Inside) && InteriorCheck.Inside(player, site.Inside.Z);
                if (inside) _entered(site);
                // Sin suelo se caería al vacío o quedaría en un tejado: se le deja donde estaba.
                else InteriorCheck.Land(player, _outside, LoadMs);
            }
            if (!inside) Clear();
            GTA.UI.Screen.FadeIn(FadeMs);
            if (!inside) _failed(player, site);
        }

        // Lo sujeta en el aire hasta que carga la colisión y confirma que hay algo que pisar.
        private static bool Stand(Ped player, Vector3 at)
        {
            player.IsPositionFrozen = true;
            player.Position = at;
            int give = Game.GameTime + LoadMs;
            bool floor = false;
            while (!floor && Game.GameTime < give)
            {
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
                Script.Wait(100);
                floor = World.Raycast(at + new Vector3(0f, 0f, 0.5f), at - new Vector3(0f, 0f, 3f),
                    IntersectFlags.Map | IntersectFlags.Objects, player).DidHit;
            }
            player.IsPositionFrozen = false;
            return floor;
        }

        private void Exit(Ped player, InteriorSite site)
        {
            var to = _outside;
            // Tras cargar partida dentro no se sabe por dónde se entró: se sale a la calle más cercana.
            if (to == Vector3.Zero || to.DistanceTo2D(site.Inside) > Reach * 2f)
                Spawn.Road(site.Inside, out to, out _heading);
            if (to == Vector3.Zero) return;
            GTA.UI.Screen.FadeOut(FadeMs);
            Script.Wait(FadeMs);
            Clear();
            player.Position = to;
            player.Heading = _heading;
            _left();
            Script.Wait(300);
            GTA.UI.Screen.FadeIn(FadeMs);
        }
    }
}
