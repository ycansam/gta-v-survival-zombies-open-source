using GTA;
using GTA.Math;
using GTA.UI;
using UltimoRefugio.Infected;
using UltimoRefugio.Refuges;
using UltimoRefugio.Resources;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

using UltimoRefugio.Config;

namespace UltimoRefugio.Events
{
    /// <summary>Llamadas de socorro y asaltos al refugio cada cierto tiempo.</summary>
    internal sealed class Emergencies
    {
        private const int IntervalMs = 420000, DurationMs = 240000;
        private readonly Community _community;
        private readonly Inventory _inventory;
        private readonly Horde _horde;
        private readonly NoiseSense _noise;
        private readonly Refuge _refuge;
        private Vector3 _place;
        private Blip _blip;
        private int _next, _ends;
        private bool _siege;

        public Emergencies(Community community, Inventory inventory, Horde horde, NoiseSense noise, Refuge refuge)
        {
            _community = community;
            _inventory = inventory;
            _horde = horde;
            _noise = noise;
            _refuge = refuge;
        }

        /// <summary>Hay una llamada en marcha.</summary>
        public bool Active => _blip != null;

        public int SecondsLeft => System.Math.Max(0, _ends - Game.GameTime) / 1000;

        public void Update(Ped player)
        {
            if (_next == 0) _next = Game.GameTime + IntervalMs / 2;
            if (_blip == null)
            {
                if (Game.GameTime >= _next) Begin(player);
                return;
            }
            if (_siege) _noise.Emit(_place, NoiseSettings.Siege, true);
            if (player.Position.DistanceTo(_place) < (_siege ? 40f : 6f) && (!_siege || Game.GameTime >= _ends - DurationMs / 2))
                Succeed();
            else if (Game.GameTime >= _ends)
            {
                _community.Cheer(-10);
                Notification.Show(_siege ? "El refugio ha sido saqueado." : "Ya no responde nadie.");
                if (_siege) _inventory.Food /= 2;
                End();
            }
        }

        public void Clear()
        {
            if (_blip != null && _blip.Exists()) _blip.Delete();
            _blip = null;
        }

        private void Begin(Ped player)
        {
            // Los refugios son zona de calma: ya no se asaltan.
            _siege = false;
            var near = Spawn.Around(player.Position, 150f, 350f);
            if (!_siege && !Spawn.Road(near, out _place, out _)) return;
            if (_siege) _place = _refuge.Position.Value;
            _ends = Game.GameTime + DurationMs;
            _blip = World.CreateBlip(_place);
            _blip.Color = BlipColor.Red;
            _blip.Name = _siege ? "Asalto al refugio" : "Llamada de socorro";
            _blip.IsFlashing = true;
            if (_siege) Assault();
            Notification.Show(_siege ? "¡Atacan el refugio! Vuelve y aguanta." : "Radio: alguien pide ayuda. Mira el mapa.");
        }

        private void Assault()
        {
            for (int i = 0; i < DensitySettings.Reduced(25); i++)
            {
                var point = World.GetSafeCoordForPed(Spawn.Around(_place, 80f, 120f), false, 16);
                if (point != Vector3.Zero) _horde.Add(World.CreateRandomPed(point), Config.InfectedKind.Runner);
            }
        }

        private void Succeed()
        {
            _community.Cheer(10);
            _inventory.Materials += 6;
            if (!_siege) _inventory.Food += 3;
            Notification.Show(_siege ? "Refugio defendido." : "Llegas a tiempo: recoges sus provisiones.");
            End();
        }

        private void End()
        {
            Clear();
            _next = Game.GameTime + IntervalMs;
        }
    }
}
