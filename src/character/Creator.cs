using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Menus;

namespace UltimoRefugio.Character
{
    /// <summary>Pantalla de creación: el jugador quieto frente a la cámara.</summary>
    internal sealed class Creator
    {
        private readonly Wardrobe _wardrobe;
        private readonly Panel _panel = new Panel();
        private Camera _camera;
        private Look _look;

        public Creator(Wardrobe wardrobe) => _wardrobe = wardrobe;

        public bool IsOpen => _look != null;

        public void Open(Look look)
        {
            _look = look;
            _look.Custom = true;
            _panel.Reset();
            _wardrobe.Wear(_look);
            Aim();
        }

        /// <summary>Verdadero en el fotograma en que se confirma.</summary>
        public bool Update()
        {
            var player = Game.Player.Character;
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            player.IsInvincible = true;
            int rows = Look.Fields.Length + 2;
            int step = _panel.Navigate(rows);
            if (step != 0 && _panel.Selected < Look.Fields.Length)
            {
                _look.Change(_panel.Selected, step);
                _wardrobe.Wear(_look);
                Aim();
            }
            var lines = Look.Fields.Select((name, i) => $"{name}:   < {_look.Describe(i)} >")
                .Concat(new[] { "Empezar con este personaje", "Jugar con el personaje de la historia" }).ToList();
            _panel.Draw("Crea tu superviviente", lines,
                new[] { "Arriba/abajo: elegir   Izquierda/derecha: cambiar   A o Enter: confirmar" }, 60f);
            if (!Panel.Accepted || _panel.Selected < Look.Fields.Length) return false;
            _look.Custom = _panel.Selected == Look.Fields.Length;
            _wardrobe.Wear(_look);
            Close();
            return true;
        }

        public void Close()
        {
            if (_look == null) return;
            _look = null;
            Function.Call(Hash.RENDER_SCRIPT_CAMS, false, true, 500, true, false);
            _camera?.Delete();
            _camera = null;
            var player = Game.Player.Character;
            player.IsInvincible = false;
            player.IsPositionFrozen = false;
        }

        // Al cambiar de modelo hay un ped nuevo: se vuelve a encuadrar.
        private void Aim()
        {
            var player = Game.Player.Character;
            player.IsPositionFrozen = true;
            var at = player.Position + player.ForwardVector * 2.6f + new Vector3(0f, 0f, 0.3f);
            if (_camera == null) _camera = World.CreateCamera(at, Vector3.Zero, 45f);
            _camera.Position = at;
            // Se mira algo a un lado para dejar sitio al menú.
            _camera.PointAt(player.Position + player.RightVector * 0.6f);
            Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false);
        }
    }
}
