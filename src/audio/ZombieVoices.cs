using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Infected;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Audio
{
    /// <summary>Cada infectado gime desde donde está, con su propia voz.</summary>
    internal sealed class ZombieVoices
    {
        private const float Range = 40f, ScreamRange = 70f, HalfAt = 6f, Muffled = 0.3f;
        private const int MaxVoices = 12;
        private const float Volume = 0.7f;

        private readonly Mixer _mixer;
        private readonly Dictionary<InfectedPed, (Voice Voice, float Muffle)> _playing =
            new Dictionary<InfectedPed, (Voice, float)>();

        public ZombieVoices(Mixer mixer) => _mixer = mixer;

        /// <param name="quiet">Dentro de un refugio no se oye a ninguno.</param>
        public void Update(IEnumerable<InfectedPed> infected, bool quiet)
        {
            if (_mixer.Clips == 0) return;
            if (quiet)
            {
                foreach (var playing in _playing.Values) playing.Voice.Stop();
                _playing.Clear();
                return;
            }
            foreach (var pair in _playing.ToList())
            {
                if (pair.Value.Voice.Done || pair.Key.IsGone)
                {
                    pair.Value.Voice.Stop();
                    _playing.Remove(pair.Key);
                }
                else Place(pair.Key, pair.Value.Voice, pair.Value.Muffle);
            }
            var listener = GameplayCamera.Position;
            // Primero los que atacan y los más cercanos.
            var speakers = infected
                .Where(z => !z.IsGone && !_playing.ContainsKey(z) && (z.JustAttacked || Game.GameTime >= z.NextVoiceAt))
                .Select(z => (Zombie: z, Distance: z.Ped.Position.DistanceTo(listener)))
                .Where(s => s.Distance < Reach(s.Zombie))
                .OrderByDescending(s => s.Zombie.JustAttacked).ThenBy(s => s.Distance);
            foreach (var speaker in speakers.ToList())
            {
                if (_playing.Count >= MaxVoices) return;
                Speak(speaker.Zombie);
            }
        }

        private void Speak(InfectedPed zombie)
        {
            bool first = zombie.NextVoiceAt == 0;
            zombie.NextVoiceAt = Game.GameTime + Spawn.Next(5000, 14000);
            // Recién aparecido: se escalonan para que no arranquen todos a la vez.
            if (first && !zombie.JustAttacked)
            {
                zombie.NextVoiceAt = Game.GameTime + Spawn.Next(200, 9000);
                return;
            }
            zombie.JustAttacked = false;
            // Detrás de una pared o bajo el suelo se oye apagado.
            float muffle = Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, Game.Player.Character, zombie.Ped, 17)
                ? 1f : Muffled;
            var (left, right) = Gains(zombie, muffle);
            _playing[zombie] = (_mixer.Play(Spawn.Next(0, _mixer.Clips), zombie.VoicePitch, left, right), muffle);
        }

        private static void Place(InfectedPed zombie, Voice voice, float muffle)
        {
            var (left, right) = Gains(zombie, muffle);
            voice.Left = left;
            voice.Right = right;
        }

        private static float Reach(InfectedPed zombie) => zombie.Kind.Screams ? ScreamRange : Range;

        // Volumen por distancia y reparto entre altavoces según la orientación de la cámara.
        private static (float Left, float Right) Gains(InfectedPed zombie, float muffle)
        {
            var offset = zombie.Ped.Position - GameplayCamera.Position;
            float distance = offset.Length();
            float near = Math.Max(0f, 1f - distance / Reach(zombie));
            // Como en la realidad: a pocos metros ya se oye la mitad, y cae a cero en el límite.
            float gain = Volume * muffle * near * near / (1f + distance / HalfAt) * (zombie.Kind.Screams ? 1.5f : 1f);
            var forward = GameplayCamera.Direction;
            var right = new Vector3(forward.Y, -forward.X, 0f).Normalized;
            float pan = distance < 0.5f ? 0f : Vector3.Dot(offset * (1f / distance), right);
            // Detrás de la cámara se oye algo más apagado.
            if (Vector3.Dot(offset, forward) < 0f) gain *= 0.75f;
            return (gain * (float)Math.Sqrt((1f - pan) / 2f), gain * (float)Math.Sqrt((1f + pan) / 2f));
        }
    }
}
