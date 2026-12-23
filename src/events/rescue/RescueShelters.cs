using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Math;

namespace UltimoRefugio.Events.Rescue
{
    /// <summary>A qué refugio hay que llevar a quien se ha socorrido: el propio o un campamento.</summary>
    internal sealed class RescueShelters
    {
        private const float WorthATrip = 150f;

        private readonly Func<Vector3?> _home;
        private readonly Func<IEnumerable<Vector3>> _camps;

        public RescueShelters(Func<Vector3?> home, Func<IEnumerable<Vector3>> camps)
        {
            _home = home;
            _camps = camps;
        }

        /// <summary>El más cercano que no esté ya al lado; el refugio propio cuenta como uno más.</summary>
        public (Vector3 At, string Name)? Pick(Vector3 from)
        {
            var all = _camps().Select(c => (At: c, Name: "el campamento de refugiados")).ToList();
            if (_home() is Vector3 home) all.Add((home, "tu refugio"));
            if (all.Count == 0) return null;
            var sorted = all.OrderBy(s => s.At.DistanceTo2D(from)).ToList();
            foreach (var shelter in sorted)
                if (shelter.At.DistanceTo2D(from) > WorthATrip) return shelter;
            return sorted[0];
        }
    }
}
