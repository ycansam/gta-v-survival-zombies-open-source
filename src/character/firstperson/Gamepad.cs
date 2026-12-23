using System.Runtime.InteropServices;

namespace UltimoRefugio.Character.FirstPerson
{
    /// <summary>El mando físico leído de XInput, para no confundirlo con la entrada que simula el mod.</summary>
    internal static class Gamepad
    {
        private const ushort ButtonA = 0x1000;
        private const float AxisMax = 32767f;

        [StructLayout(LayoutKind.Sequential)]
        private struct State
        {
            public uint Packet;
            public ushort Buttons;
            public byte LeftTrigger, RightTrigger;
            public short LeftX, LeftY, RightX, RightY;
        }

        [DllImport("xinput1_4.dll")]
        private static extern uint XInputGetState(uint index, out State state);

        /// <summary>A pulsada e inclinación (0 a 1 o más) del joystick izquierdo, sumando todos los mandos.</summary>
        public static void Read(out bool a, out float tilt)
        {
            a = false;
            tilt = 0f;
            for (uint i = 0; i < 4; i++)
            {
                if (XInputGetState(i, out var state) != 0) continue;
                a |= (state.Buttons & ButtonA) != 0;
                float x = state.LeftX / AxisMax, y = state.LeftY / AxisMax;
                tilt = System.Math.Max(tilt, (float)System.Math.Sqrt(x * x + y * y));
            }
        }
    }
}
