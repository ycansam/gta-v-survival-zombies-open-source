using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Interiors.Registry
{
    /// <summary>Lectura instantánea del interior de una entidad.</summary>
    internal struct InteriorReading
    {
        public int Handle;
        public uint Hash;
        public Vector3 Position;
        public int Room;
        public bool Ready;
    }

    /// <summary>Consulta los natives del interior en el que está un ped.</summary>
    internal sealed class InteriorProbe
    {
        private const ulong LocationAndName = 0x252BDC06B73FA6EAUL;

        public InteriorReading Read(Ped ped)
        {
            var r = new InteriorReading();
            int handle = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, ped);
            if (handle == 0)
            {
                Vector3 p = ped.Position;
                handle = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, p.X, p.Y, p.Z);
            }
            if (handle == 0) return r;
            r.Handle = handle;
            var pos = new OutputArgument();
            var name = new OutputArgument();
            Function.Call((Hash)LocationAndName, handle, pos, name);
            r.Position = pos.GetResult<Vector3>();
            r.Hash = (uint)name.GetResult<int>();
            r.Room = Function.Call<int>(Hash.GET_ROOM_KEY_FROM_ENTITY, ped);
            r.Ready = Function.Call<bool>(Hash.IS_INTERIOR_READY, handle);
            return r;
        }
    }
}
