using GTA;
using GTA.Native;

namespace UltimoRefugio.Survivors
{
    /// <summary>El jugador puede atacar y matar a cualquiera, sea del bando que sea.</summary>
    internal static class OpenSeason
    {
        private const float Reach = 120f;

        // Ni gritos ni frases del juego al pelear.
        private static void Hush(Ped ped)
        {
            Function.Call(Hash.STOP_PED_SPEAKING, ped, true);
            Function.Call(Hash.STOP_CURRENT_PLAYING_AMBIENT_SPEECH, ped);
        }

        public static void Update(Ped player)
        {
            Function.Call(Hash.SET_CAN_ATTACK_FRIENDLY, player, true, false);
            Hush(player);
            foreach (var ped in World.GetNearbyPeds(player, Reach))
            {
                if (!ped.Exists() || ped.IsDead) continue;
                // El perro compañero sigue invencible y sin poder apuntarse.
                if (UltimoRefugio.Companion.DogIdentity.Is(ped)) continue;
                Hush(ped);
                // Los quejidos de persona sobran en los demás; el jugador conserva los suyos.
                Function.Call(Hash.DISABLE_PED_PAIN_AUDIO, ped, true);
                // El reparto de la campaña sigue invencible: si muere, la misión no tiene salida.
                if (UltimoRefugio.Campaign.Stage.CastIdentity.Is(ped)) continue;
                Function.Call(Hash.SET_CAN_ATTACK_FRIENDLY, ped, true, false);
                Function.Call(Hash.SET_PED_CAN_BE_TARGETTED, ped, true);
                Function.Call(Hash.SET_PED_CAN_BE_TARGETTED_BY_PLAYER, ped, Game.Player, true);
                if (ped.IsInvincible) ped.IsInvincible = false;
            }
        }
    }
}
