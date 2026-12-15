using System.IO;
using GTA;

namespace UltimoRefugio.Character
{
    /// <summary>Modo inmortal, a elección del jugador; se recuerda entre sesiones.</summary>
    internal sealed class Immortality
    {
        private readonly string _path;

        public Immortality(string path)
        {
            _path = path;
            On = !File.Exists(path) || File.ReadAllText(path).Trim() != "0";
        }

        public bool On { get; private set; }

        public void Toggle()
        {
            On = !On;
            File.WriteAllText(_path, On ? "1" : "0");
            GTA.UI.Screen.ShowSubtitle(On ? "Inmortal: ~g~sí" : "Inmortal: ~r~no");
        }

        /// <summary>Rellena la vida: hay daños que no pasan por el juego (hambre, golpes del mod).</summary>
        public void Heal(Ped player)
        {
            if (On && player.IsAlive && player.Health < player.MaxHealth) player.Health = player.MaxHealth;
        }
    }
}
