using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Companion
{
    /// <summary>Perro de muestra en la pantalla de creación: deja ver y elegir su aspecto.</summary>
    internal sealed class DogPreview
    {
        private readonly DogLook _look;
        private Model _model = new Model("a_c_rottweiler");
        private Ped _dog;
        private int _tries;

        public DogPreview(DogLook look) { _look = look; }

        /// <summary>Nombre del aspecto actual, o un texto de espera mientras no hay modelo.</summary>
        public string Describe() => Alive ? _look.Describe(_dog) : "cargando...";

        private bool Alive => _dog != null && _dog.Exists();

        /// <summary>Lo crea a la derecha del jugador (mirando a la cámara) si aún no existe.</summary>
        public void Update(Ped player)
        {
            if (Alive) return;
            if (!_model.IsValid || !_model.IsLoaded && ++_tries > 200) { _model = new Model("a_c_shepherd"); _tries = 0; }
            if (!_model.IsLoaded) { _model.Request(); return; }
            var point = player.Position + player.ForwardVector * 0.9f + player.RightVector * 1.1f;
            _dog = World.CreatePed(_model, point);
            if (_dog == null) return;
            _dog.IsPersistent = true;
            _dog.IsInvincible = true;
            _dog.IsPositionFrozen = true;
            _dog.Heading = player.Heading;
            _look.Apply(_dog);
        }

        /// <summary>Pasa al aspecto siguiente (+1) o anterior (-1).</summary>
        public void Change(int step)
        {
            if (Alive) _look.Cycle(_dog, step);
        }

        public void Close()
        {
            if (Alive) _dog.Delete();
            _dog = null;
            _tries = 0;
            _model.MarkAsNoLongerNeeded();
        }
    }
}
