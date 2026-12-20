using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Dos transportes nunca coinciden en una entrega: cada destino tiene un solo turno a la vez. Quien llega
    /// con el destino ocupado espera fuera; el turno acaba cuando el que lo tenía ya se ha alejado.
    /// </summary>
    internal sealed class Deliveries
    {
        private const float Same = 150f, Queue = 300f, Clear = 250f;
        private const int LeaseMs = 300000;

        private sealed class Lease
        {
            public Convoy Holder;
            public int Since;
        }

        private readonly List<Vector3> _sites = new List<Vector3>();
        private readonly Dictionary<int, Lease> _leases = new Dictionary<int, Lease>();

        public Deliveries()
        {
            // Los extremos de las rutas, juntando los que están en el mismo sitio.
            foreach (var route in ConvoySettings.Routes)
                foreach (var end in new[] { route[0], route[route.Length - 1] })
                    if (!_sites.Any(s => s.DistanceTo2D(end) < Same)) _sites.Add(end);
        }

        public void Update(IReadOnlyList<Convoy> convoys)
        {
            foreach (var convoy in convoys) convoy.Queued = false;
            for (int i = 0; i < _sites.Count; i++)
            {
                _leases.TryGetValue(i, out var lease);
                if (lease != null && !Holds(lease, convoys, _sites[i])) lease = null;
                var arriving = convoys.Where(c => !c.Wrecked && c.Final && c.Target.DistanceTo2D(_sites[i]) < Same && c.Remaining < Queue).ToList();
                if (lease == null && arriving.Count > 0)
                    lease = new Lease { Holder = arriving.OrderBy(c => c.Remaining).First(), Since = Game.GameTime };
                _leases[i] = lease;
                foreach (var convoy in arriving) convoy.Queued = lease != null && convoy != lease.Holder;
            }
        }

        // Sigue siendo suyo mientras llega, está parado o aún no se ha alejado; con tope por si se queda atascado.
        private static bool Holds(Lease lease, IReadOnlyList<Convoy> convoys, Vector3 site)
        {
            var holder = lease.Holder;
            if (holder.Wrecked || !convoys.Contains(holder) || Game.GameTime - lease.Since > LeaseMs) return false;
            return holder.Final || holder.Stopped || holder.At.DistanceTo2D(site) < Clear;
        }
    }
}
