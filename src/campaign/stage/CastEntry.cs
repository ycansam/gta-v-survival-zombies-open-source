using GTA;
using GTA.Math;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>Lo que la campaña quiere que exista; la entidad del juego se crea cuando el sitio está cerca.</summary>
    internal sealed class CastEntry
    {
        public string Id;
        public Entity Entity;

        // Personaje
        public Role? Role;
        public Act Act;
        public Vector3? Target;
        public bool Dirty;
        public string Ride;
        public int Seat;

        // Vehículo u objeto
        public string Model;
        public Vector3? DriveTo;
        public float Speed;
        public bool DriveDirty;
        public RouteDriver Chauffeur;
        /// <summary>Momento a partir del cual se puede volver a intentar crearlo.</summary>
        public int NextTry;

        public Vector3 Position;
        /// <summary>Donde lo puso el guion: ahí vuelve un vehículo destruido.</summary>
        public Vector3 Home;
        public float Heading;

        public bool IsActor => Role.HasValue;

        public bool Exists => Entity != null && Entity.Exists();

        public Vector3 Where => Exists ? Entity.Position : Position;
    }
}
