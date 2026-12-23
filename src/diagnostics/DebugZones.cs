using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>
    /// En depuración, círculos de color sobre refugios, zonas seguras, bases militares y nidos (leyenda en pantalla).
    /// Se crean por tandas pequeñas y se borran al desactivar la depuración.
    /// </summary>
    internal sealed class DebugZones
    {
        /// <summary>Tope propio de blips de área/radio de este mapa.</summary>
        public const int MaxBlips = 120;
        private const int PerFrame = 4, Alpha = 90;
        private const float NestRadius = 25f;

        private readonly List<Blip> _blips = new List<Blip>();
        private List<(Vector3 At, float Radius, BlipColor Color, string Name)> _pending;
        private Vector3? _home;
        private int _next;

        public void Update(bool on)
        {
            if (!on) { Clear(); return; }
            if (_pending == null || _home != SafeZones.Home)
            {
                Clear();
                _home = SafeZones.Home;
                _pending = Build();
                _next = 0;
            }
            for (int n = 0; n < PerFrame && _next < _pending.Count && _blips.Count < MaxBlips; n++, _next++)
            {
                var zone = _pending[_next];
                var blip = Function.Call<Blip>(Hash.ADD_BLIP_FOR_RADIUS, zone.At.X, zone.At.Y, zone.At.Z, zone.Radius);
                blip.Color = zone.Color;
                blip.Alpha = Alpha;
                blip.Name = zone.Name;
                _blips.Add(blip);
            }
        }

        public void Draw() => new GTA.UI.TextElement(
            "Depuración: zonas  ~g~seguras  ~b~refugios y bases  ~p~nidos", new PointF(10f, 166f), 0.3f, Color.White,
            GTA.UI.Font.ChaletLondon, GTA.UI.Alignment.Left, true, true).Draw();

        public void Clear()
        {
            foreach (var blip in _blips) if (blip.Exists()) blip.Delete();
            _blips.Clear();
            _pending = null;
        }

        private static List<(Vector3, float, BlipColor, string)> Build()
        {
            var list = new List<(Vector3, float, BlipColor, string)>();
            if (SafeZones.Home is Vector3 home) list.Add((home, SurvivalSettings.RefugeRadius, BlipColor.Green, "Zona segura: tu refugio"));
            foreach (var zone in CampaignZones.All) list.Add((zone.Center, zone.Radius, BlipColor.Blue, zone.Name));
            foreach (var s in StrongholdSettings.All)
                list.Add((s.Center, StrongholdSettings.Radius * 1.3f, s.Army ? BlipColor.Blue : BlipColor.Green,
                    s.Army ? "Base militar" : "Zona segura: " + s.Name));
            foreach (var o in OutpostSettings.All)
                list.Add((o.Position, SafeZones.Radius(o), o.Military ? BlipColor.Blue : BlipColor.Green,
                    o.Military ? "Base: " + o.Name : "Refugio: " + o.Name));
            foreach (var nest in NestSites.All) list.Add((nest, NestRadius, BlipColor.Purple, "Nido"));
            return list.Take(MaxBlips).ToList();
        }
    }
}
