using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Refuges
{
    /// <summary>Puntos donde se puede registrar un refugio: marcador 3D (flecha y cilindro), etiqueta y blip de corto alcance.</summary>
    internal sealed class RefugePoints
    {
        /// <summary>Distancia a la que se dibuja la flecha, la etiqueta y el radio de activación (m).</summary>
        public const float MarkerRange = 60f, LabelRange = 25f, BlipRange = 300f, ActivateRadius = 4f;

        /// <summary>Radio (m) dentro del cual el jugador cuenta como «sobre el marcador»: solo ahí avanza fijar el refugio.</summary>
        public const float ExactRadius = 1.5f;

        /// <summary>Distancia a la que se ve el rayo de luz del punto destacado (m).</summary>
        public const float BeamRange = 150f;

        // Con el interruptor refugio_punto_exacto (por defecto activo) el refugio se fija en el punto y hay que estar sobre el marcador.
        public static bool ExactOn => UltimoRefugio.Diagnostics.Switches.On("refugio_punto_exacto");

        private readonly Dictionary<int, Blip> _blips = new Dictionary<int, Blip>();
        private readonly Dictionary<int, float> _ground = new Dictionary<int, float>();
        private int _nextBlipCheck;
        private Vector3 _flashAt;
        private int _flashStart = -100000;
        private const int FlashMs = 1600;

        /// <summary>El punto más cercano dentro del radio de activación, o -1.</summary>
        public int Active(Vector3 at)
        {
            int best = -1;
            float bestDistance = ActivateRadius;
            for (int i = 0; i < RefugePointSites.All.Length; i++)
            {
                // Solo cuenta si el marcador está dibujado (suelo cargado).
                if (!_ground.ContainsKey(i)) continue;
                float d = RefugePointSites.All[i].Position.DistanceTo2D(at);
                if (d > bestDistance) continue;
                best = i;
                bestDistance = d;
            }
            return best;
        }

        public string NameOf(int index) => RefugePointSites.All[index].Name;

        /// <summary>Verdadero si el jugador está dentro del radio exacto del punto (siempre verdadero con el interruptor apagado).</summary>
        public bool Exact(int index, Vector3 at) =>
            !ExactOn || RefugePointSites.All[index].Position.DistanceTo2D(at) <= ExactRadius;

        /// <summary>Posición exacta del punto con el suelo cargado, a la altura del jugador (suelo + 1 m).</summary>
        public Vector3 Spot(int index)
        {
            var p = RefugePointSites.All[index].Position;
            return new Vector3(p.X, p.Y, (_ground.TryGetValue(index, out float z) ? z : p.Z) + 1f);
        }

        /// <summary>Efecto de «refugio establecido»: sonido de checkpoint y destello en el punto.</summary>
        public void Celebrate(Vector3 spot)
        {
            _flashAt = new Vector3(spot.X, spot.Y, spot.Z - 1f);
            _flashStart = Game.GameTime;
            Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "CHECKPOINT_PERFECT", "HUD_MINI_GAME_SOUNDSET", true);
        }

        /// <summary>Dibuja los marcadores (solo con el suelo cargado) y mantiene los blips. Solo el punto más cercano lleva el marcador completo.</summary>
        /// <param name="progress">Avance de mantener (0 a 1) sobre el punto.</param>
        /// <param name="blocked">Faltan materiales o hay infectados: el marcador se pone rojo.</param>
        /// <param name="assigned">Posición del refugio asignado, si lo hay: su punto se dibuja en azul.</param>
        public void Update(Vector3 player, float progress, bool blocked, Vector3? assigned)
        {
            if (Game.GameTime >= _nextBlipCheck)
            {
                _nextBlipCheck = Game.GameTime + 1500;
                SyncBlips(player);
            }
            DrawFlash();
            int best = -1;
            float bestD = BeamRange;
            for (int i = 0; i < RefugePointSites.All.Length; i++)
            {
                float d = RefugePointSites.All[i].Position.DistanceTo2D(player);
                if (d > MarkerRange) _ground.Remove(i);
                if (d < bestD) { best = i; bestD = d; }
            }
            if (best >= 0 && bestD > MarkerRange && !IsAssigned(best, assigned))
                DrawFar(best);
            for (int i = 0; i < RefugePointSites.All.Length; i++)
            {
                var site = RefugePointSites.All[i];
                float d = site.Position.DistanceTo2D(player);
                if (d > MarkerRange || !TryGround(i, site.Position, out float z)) continue;
                var ground = new Vector3(site.Position.X, site.Position.Y, z);
                if (IsAssigned(i, assigned)) { if (i == best) DrawAssigned(ground, d); else RefugeMarker.Small(ground, RefugeMarker.Assigned); continue; }
                if (i != best) { RefugeMarker.Small(ground, RefugeMarker.Available); continue; }
                bool inside = d <= ExactRadius;
                var tone = blocked && d <= ActivateRadius ? RefugeMarker.Blocked : inside ? RefugeMarker.Inside : RefugeMarker.Available;
                RefugeMarker.Full(ground, tone, inside ? progress : 0f, d <= MarkerRange);
                if (d <= ActivateRadius && !inside) Label("Acércate al marcador", ground + new Vector3(0f, 0f, 3.2f));
                else if (d <= LabelRange) Label("Posible refugio: " + site.Name, ground + new Vector3(0f, 0f, 3.2f));
            }
        }

        private static bool IsAssigned(int index, Vector3? assigned) =>
            assigned.HasValue && RefugePointSites.All[index].Position.DistanceTo2D(assigned.Value) <= ActivateRadius;

        // Punto destacado fuera del alcance del suelo cargado: solo el rayo de luz, con la altura aproximada de la tabla.
        private static void DrawFar(int index) =>
            RefugeMarker.Beam(RefugePointSites.All[index].Position);

        private void DrawAssigned(Vector3 ground, float d)
        {
            RefugeMarker.Full(ground, RefugeMarker.Assigned, 0f, false);
            if (d <= LabelRange) Label("Tu refugio", ground + new Vector3(0f, 0f, 3.2f));
        }

        private void DrawFlash()
        {
            int e = Game.GameTime - _flashStart;
            if (e < 0 || e > FlashMs) return;
            RefugeMarker.Flash(_flashAt, e / (float)FlashMs);
        }

        public void ClearBlips()
        {
            foreach (var blip in _blips.Values) if (blip != null && blip.Exists()) blip.Delete();
            _blips.Clear();
            _ground.Clear();
        }

        private bool TryGround(int index, Vector3 at, out float z)
        {
            if (_ground.TryGetValue(index, out z)) return true;
            // Primero desde poco por encima de la altura de la tabla (así un interior no da el tejado); si no cuadra, desde arriba.
            var result = new OutputArgument();
            bool ok = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + 3f, result, false);
            z = ok ? result.GetResult<float>() : 0f;
            if (!ok || System.Math.Abs(z - at.Z) > 8f)
            {
                var high = new OutputArgument();
                if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + 60f, high, false)) { if (!ok) return false; }
                else z = high.GetResult<float>();
            }
            _ground[index] = z;
            return true;
        }

        private static void Label(string text, Vector3 at)
        {
            var x = new OutputArgument();
            var y = new OutputArgument();
            if (!Function.Call<bool>(Hash.GET_SCREEN_COORD_FROM_WORLD_COORD, at.X, at.Y, at.Z, x, y)) return;
            UiKit.Text(text, x.GetResult<float>() * 1280f, y.GetResult<float>() * 720f, 0.32f, UiTheme.Text, GTA.UI.Alignment.Center, true);
        }

        private void SyncBlips(Vector3 player)
        {
            for (int i = 0; i < RefugePointSites.All.Length; i++)
            {
                var site = RefugePointSites.All[i];
                bool near = site.Position.DistanceTo2D(player) <= BlipRange;
                bool has = _blips.TryGetValue(i, out Blip blip) && blip != null && blip.Exists();
                if (near && !has)
                {
                    blip = World.CreateBlip(site.Position);
                    blip.Sprite = BlipSprite.Standard;
                    blip.Color = BlipColor.Yellow;
                    blip.Scale = 0.55f;
                    blip.Name = "Posible refugio";
                    blip.IsShortRange = true;
                    _blips[i] = blip;
                }
                else if (!near && has)
                {
                    blip.Delete();
                    _blips.Remove(i);
                }
            }
        }
    }
}
