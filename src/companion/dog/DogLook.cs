using System;
using GTA;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Companion
{
    /// <summary>
    /// Aspecto del perro: el modelo trae varias combinaciones de modelo/textura. Se elige al crear el personaje y con la
    /// tecla de depuración (cicla por todas); se guarda en la partida (línea <c>perro=</c>, ver <see cref="DogHome"/>).
    /// </summary>
    internal sealed class DogLook
    {
        private int _drawable, _texture, _index;
        private bool _keyDown, _logged;

        /// <summary>Texto para guardar en la partida.</summary>
        public string Serialize() => $"{_drawable},{_texture},{_index}";

        /// <summary>Recupera el aspecto guardado; un texto inválido deja el aspecto por defecto.</summary>
        public void Restore(string text)
        {
            _drawable = _texture = _index = 0;
            var parts = (text ?? "").Split(',');
            if (parts.Length != 3 || !int.TryParse(parts[0], out int d) || !int.TryParse(parts[1], out int t)
                || !int.TryParse(parts[2], out int i) || d < 0 || t < 0 || i < 0) return;
            _drawable = d; _texture = t; _index = i;
        }

        /// <summary>Pone el aspecto guardado (o la primera combinación) al crear o reaparecer.</summary>
        public void Apply(Ped dog)
        {
            if (!_logged) { _logged = true; LogCounts(dog); }
            Set(dog);
        }

        /// <summary>Pasa a otra combinación (<paramref name="step"/> = +1 o -1) y la aplica; devuelve el total.</summary>
        public int Cycle(Ped dog, int step)
        {
            int total = Total(dog);
            if (total <= 0) return 0;
            _index = ((_index + step) % total + total) % total;
            FromIndex(dog, _index);
            Set(dog);
            return total;
        }

        /// <summary>«Rottweiler 3/12»: raza y número de aspecto sobre el total del modelo.</summary>
        public string Describe(Ped dog)
        {
            int total = Total(dog);
            string breed = dog.Model.Hash == Game.GenerateHash("a_c_shepherd") ? "Pastor alemán" : "Rottweiler";
            return total > 0 ? $"{breed} {_index + 1} / {total}" : breed;
        }

        /// <summary>Una pulsación de la tecla pasa a la siguiente combinación.</summary>
        public void Poll(Ped dog)
        {
            bool down = Game.IsKeyPressed(Controls.DogLook);
            bool pressed = down && !_keyDown;
            _keyDown = down;
            if (!pressed || dog == null || !dog.Exists()) return;
            int total = Cycle(dog, 1);
            if (total <= 0) return;
            UltimoRefugio.Ui.Notices.Status($"Perro: aspecto {_index + 1}/{total}", 2500);
            Breadcrumb.Step($"perro: aspecto {_drawable}/{_texture}");
        }

        private void Set(Ped dog)
        {
            // Un aspecto guardado para otra raza puede no existir en este modelo: se vuelve al primero.
            int drawables = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, dog, 0);
            if (_drawable >= drawables || _texture >= Math.Max(1, Textures(dog, _drawable))) { _drawable = 0; _texture = 0; _index = 0; }
            Function.Call(Hash.SET_PED_COMPONENT_VARIATION, dog, 0, _drawable, _texture, 0);
        }

        private static int Textures(Ped dog, int drawable) =>
            Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, dog, 0, drawable);

        private static int Total(Ped dog)
        {
            int drawables = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, dog, 0), total = 0;
            for (int d = 0; d < drawables; d++) total += Math.Max(1, Textures(dog, d));
            return total;
        }

        private void FromIndex(Ped dog, int index)
        {
            int drawables = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, dog, 0);
            for (int d = 0; d < drawables; d++)
            {
                int n = Math.Max(1, Textures(dog, d));
                if (index < n) { _drawable = d; _texture = index; return; }
                index -= n;
            }
        }

        private static void LogCounts(Ped dog)
        {
            for (int c = 0; c < 12; c++)
            {
                int d = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, dog, c);
                if (d > 0) Breadcrumb.Step($"perro: componente {c} tiene {d} modelos, textura0={Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, dog, c, 0)}");
            }
        }
    }
}
