using GTA.Math;

namespace Rodaje
{
    /// <summary>Sobre qué gira la cámara.</summary>
    internal enum Anchor { Place, Player, Infected, Car }

    /// <summary>Qué hace el personaje mientras se rueda. Hidden: no sale en el plano.</summary>
    internal enum Act { Hidden, Stand, Walk, Run, Drive, Shoot }

    /// <summary>Posición de cámara relativa al ancla: ángulo (0 = delante), distancia, altura, altura de la mira y lente.</summary>
    internal struct Pose
    {
        public float Angle, Distance, Height, Look, Fov;

        public Pose(float angle, float distance, float height, float look, float fov)
        {
            Angle = angle; Distance = distance; Height = height; Look = look; Fov = fov;
        }
    }

    internal sealed class Shot
    {
        public string Id;
        public Vector3 Place;
        public int Hour;
        public string Weather;
        public Anchor Anchor;
        public Act Act;
        public Pose From, To;
        public float Seconds = 8f;
        /// <summary>Peatones que se añaden alrededor; el mod los convierte en infectados.</summary>
        public int Crowd;
    }
}
