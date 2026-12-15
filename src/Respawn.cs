using GTA;
using GTA.Native;
using GTA.UI;

namespace UltimoRefugio
{
    /// <summary>Morir no pasa por el hospital: se frena al juego, se levanta al jugador y se carga.</summary>
    internal static class Respawn
    {
        /// <summary>En cada fotograma mientras manda el mod: el juego no reaparece a nadie por su cuenta.</summary>
        public static void Hold()
        {
            Function.Call(Hash.PAUSE_DEATH_ARREST_RESTART, true);
            Function.Call(Hash.SET_FADE_OUT_AFTER_DEATH, false);
        }

        /// <summary>Con el mod apagado todo vuelve a ser como en el juego.</summary>
        public static void Release()
        {
            Function.Call(Hash.PAUSE_DEATH_ARREST_RESTART, false);
            Function.Call(Hash.SET_FADE_OUT_AFTER_DEATH, true);
        }

        /// <summary>Deja la pantalla en negro y al jugador en pie, listo para cargar la partida.</summary>
        public static void Revive(Ped player)
        {
            Screen.FadeOut(900);
            Script.Wait(1600);
            var at = player.Position;
            Function.Call(Hash.IGNORE_NEXT_RESTART, true);
            Function.Call(Hash.NETWORK_RESURRECT_LOCAL_PLAYER, at.X, at.Y, at.Z, player.Heading, false, false);
            Function.Call(Hash.FORCE_GAME_STATE_PLAYING);
            Function.Call(Hash.ANIMPOSTFX_STOP_ALL);
            Game.TimeScale = 1f;
            Script.Wait(200);
        }
    }
}
