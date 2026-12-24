using System;
using UltimoRefugio.Vehicles;

namespace ActionSim
{
    internal static class DoorChecks
    {
        public static void Run(Action<bool, string> check)
        {
            // Sedán: medio ancho 1 m, bisagra delantera a 0,9 m y trasera a -0,2 m.
            DoorSection At(float x, float y) => DoorReach.At(x, y, 1f, 0.9f, -0.2f);
            check(At(1.5f, 0.9f) == DoorSection.Front, "puerta: junto a la bisagra delantera");
            check(At(1.5f, 0f) == DoorSection.Front, "puerta: a media puerta delantera");
            check(At(-2.3f, 0.3f) == DoorSection.Front, "puerta: un paso separado, lado del conductor");
            check(At(1.5f, -0.6f) == DoorSection.Rear, "puerta: trasera");
            check(At(2.8f, 0.3f) == DoorSection.None, "puerta: demasiado lejos");
            check(At(0.2f, 0.3f) == DoorSection.None, "puerta: encima del techo");
            check(At(1.5f, 2.0f) == DoorSection.None, "puerta: junto al morro");
            check(At(1.5f, -2.0f) == DoorSection.None, "puerta: junto al maletero");
            check(DoorReach.At(1.5f, -0.5f, 1f, 0.7f, null) == DoorSection.Front, "puerta: dos puertas, parte de atrás de la puerta");
            float middle = DoorReach.Anchor(DoorSection.Front, 0.9f, -0.2f);
            check(At(1.5f, middle) == DoorSection.Front, "puerta: el aviso cae dentro de su puerta");
        }
    }
}
