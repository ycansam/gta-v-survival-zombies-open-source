using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Enterables
{
    /// <summary>La flecha clásica de GTA sobre la puerta (marcador tipo 0, cono hacia abajo, amarillo verdoso).</summary>
    internal static class EnterableMarker
    {
        public static void Draw(Vector3 door)
        {
            Function.Call(Hash.DRAW_MARKER, 0, door.X, door.Y, door.Z + 2.1f, 0f, 0f, 0f, 0f, 0f, 0f,
                0.5f, 0.5f, 0.5f, 190, 235, 40, 200, true, true, 2, false, 0, 0, false);
        }
    }
}
