using GTA;
using GTA.Math;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Lo que un infectado sabe de su presa: dónde la vio por última vez. Si deja de verla, va a ese punto y no a donde está ahora.
    /// </summary>
    internal sealed class Trail
    {
        public const int HideAfterMs = 800, TrackMs = 3000, HintMs = 4000;
        public const float Touch = 2.5f, HintError = 0.25f, HintErrorMax = 4f, Repath = 3f;

        public Vector3 LastKnown, Home;
        public int SeenAt, HeardAt, BlindUntil, For;

        /// <summary>Hace un momento que no la ve: ya no va a por ella sino al último punto donde la vio.</summary>
        public bool Hidden => Game.GameTime - SeenAt > HideAfterMs;
        public bool Blind => Game.GameTime < BlindUntil;
        public bool Fresh => Game.GameTime - System.Math.Max(SeenAt, HeardAt) < TrackMs;

        /// <summary>La ve, la toca o le dispara: sabe exactamente dónde está.</summary>
        public void Mark(Ped target)
        {
            For = target.Handle;
            LastKnown = target.Position;
            SeenAt = HeardAt = Game.GameTime;
            BlindUntil = 0;
        }

        /// <summary>Solo la nota (o la oye): una pista con error, y solo poco después de haberla visto.</summary>
        public bool Hint(Ped target, float distance)
        {
            if (For != target.Handle || Game.GameTime - SeenAt > HintMs) return false;
            float error = System.Math.Min(HintErrorMax, distance * HintError);
            if (LastKnown.DistanceTo(target.Position) > error + 1f) LastKnown = Spawn.Around(target.Position, 0f, error);
            HeardAt = Game.GameTime;
            return true;
        }

        /// <summary>Pierde del todo a la presa durante un rato (p. ej. al bajarse ella del coche).</summary>
        public void Blindfold(int ms)
        {
            BlindUntil = Game.GameTime + ms;
            SeenAt = HeardAt = 0;
        }
    }
}
