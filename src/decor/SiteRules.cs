using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Math;
using UltimoRefugio.Config;

namespace UltimoRefugio.Decor
{
    /// <summary>Dónde no se pone decorado: refugios, campamentos, muelles, atascos, plazas de aparcamiento y piezas apuntadas.</summary>
    internal sealed class SiteRules
    {
        private readonly Func<Vector3, bool> _jamsNear;
        private readonly Func<Vector3, float, bool> _slotNear, _layoutNear;
        private readonly Func<IEnumerable<Vector3>> _docks;

        public SiteRules(Func<Vector3, bool> jamsNear, Func<Vector3, float, bool> slotNear, Func<Vector3, float, bool> layoutNear, Func<IEnumerable<Vector3>> docks)
        {
            _jamsNear = jamsNear;
            _slotNear = slotNear;
            _layoutNear = layoutNear;
            _docks = docks;
        }

        public bool Allowed(Vector3 p) =>
            !SafeZones.Contains(p, 15f) && !CampZones.Blocked(p, 30f)
            && !_docks().Any(d => d.DistanceTo2D(p) < 40f)
            && !_jamsNear(p) && !_slotNear(p, 3.5f) && !_layoutNear(p, 2.5f);
    }
}
