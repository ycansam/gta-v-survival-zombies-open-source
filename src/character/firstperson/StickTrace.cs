using System;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Native;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Character.FirstPerson
{
    /// <summary>Diagnóstico temporal de caminar/correr: anota en carrera.txt lo que se lee y lo que hace el personaje.</summary>
    internal sealed class StickTrace
    {
        private const int EveryMs = 500, MaxLines = 400;
        private int _next, _lines;

        public void Note(Ped player, float tilt, float from, bool a, bool injected, bool capped)
        {
            if (tilt < 0.2f || Game.GameTime < _next || _lines >= MaxLines) return;
            _next = Game.GameTime + EveryMs;
            float x = Function.Call<float>(Hash.GET_CONTROL_NORMAL, 0, (int)Control.MoveLeftRight);
            float y = Function.Call<float>(Hash.GET_CONTROL_NORMAL, 0, (int)Control.MoveUpDown);
            string line = string.Format(CultureInfo.InvariantCulture,
                "{0:HH:mm:ss} mando={1:0.00} juego={2:0.00} corte={3:0.00} A={4} simulaA={5} tope={6} vista={7} vel={8:0.00} anda={9} corre={10} esprinta={11}",
                DateTime.Now, tilt, Math.Sqrt(x * x + y * y), from, a, injected, capped,
                Function.Call<int>(Hash.GET_FOLLOW_PED_CAM_VIEW_MODE), player.Speed,
                player.IsWalking, player.IsRunning, player.IsSprinting);
            try
            {
                string file = Path.Combine(Switches.Folder, "carrera.txt");
                // Cada carga del mod empieza el archivo de cero.
                if (_lines++ == 0) File.WriteAllText(file, line + Environment.NewLine);
                else File.AppendAllText(file, line + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
