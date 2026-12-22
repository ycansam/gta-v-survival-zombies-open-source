using GTA.Math;
using UltimoRefugio.Config;

namespace UltimoRefugio.Lighting
{
    /// <summary>Una luz real del escenario: posición fija, interior y estado decidido por semilla.</summary>
    internal sealed class AmbientLamp
    {
        public readonly Vector3 Position;
        public readonly LampKind Kind;
        public readonly int Interior;
        public readonly uint Id;
        public readonly int Phase, WindowMs;
        public LampState State = LampState.Good;
        public LampProfile Profile;
        public string ResolvedType;
        public float Distance2;

        public AmbientLamp(Vector3 position, LampKind kind, int interior, int seed)
        {
            Position = position;
            Kind = kind;
            Interior = interior;
            Id = LampHash.Of(seed, (int)(position.X * 4f), (int)(position.Y * 4f), (int)(position.Z * 4f));
            Phase = (int)(LampHash.Mix(Id, 7) % 100000);
            WindowMs = LightingSettings.WindowMinMs + (int)(LampHash.Mix(Id, 11) % LightingSettings.WindowSpanMs);
        }

        /// <summary>Decide perfil y estado una vez por tipo de interior (o de calle); las zonas oscuras apagan todo lo que cae en ellas.</summary>
        public void Resolve(string type, int seed)
        {
            if (ResolvedType == type) return;
            ResolvedType = type;
            bool white = LampHash.Mix(Id, 3) % 2 == 0;
            Profile = Interior != 0 ? LightingSettings.Interior(type)
                : Kind == LampKind.Street ? (white ? LightingSettings.StreetWhite : LightingSettings.Street)
                : Kind == LampKind.Signal ? LightingSettings.Signal : LightingSettings.ExteriorWall;
            int cx = (int)System.Math.Floor(Position.X / LightingSettings.ZoneCell), cy = (int)System.Math.Floor(Position.Y / LightingSettings.ZoneCell);
            int roll = (int)(LampHash.Mix(Id, 5) % 100);
            if (LampHash.Of(seed, cx, cy, 99) % 100 < LightingSettings.DarkZonePercent || roll < Profile.Dead) State = LampState.Dead;
            else State = roll < Profile.Dead + Profile.Faulty ? LampState.Faulty : LampState.Good;
        }
    }
}
