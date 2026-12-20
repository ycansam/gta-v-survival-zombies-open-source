using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Manchas de sangre en el suelo (decals del juego) que no caducan. Guarda las últimas <see cref="MaxStains"/>; al superarlas
    /// quita solo las más antiguas. Limita cuántas se crean por fotograma para no dar tirones.
    /// </summary>
    internal sealed class BloodStains
    {
        public const int MaxStains = 420, PerFrame = 8;
        private const float Forever = 1000000f;
        // 1010 salpicadura, 1030 charco/mancha direccional.
        private const int Splat = 1010, Pool = 1030;
        private readonly Queue<int> _handles = new Queue<int>();
        private readonly Queue<(Vector3 At, Vector3 Way, float Size, int Type)> _pending = new Queue<(Vector3, Vector3, float, int)>();
        private readonly Random _random = new Random();

        public int Total => _handles.Count;

        /// <summary>Encola charco, salpicaduras esparcidas y estela; devuelve cuántas manchas se han encolado.</summary>
        public int Splash(Vector3 at, Vector3 way, float speed)
        {
            int before = _pending.Count;
            float power = Math.Min(3.5f, 1.0f + speed / 7f);
            _pending.Enqueue((at, way, 1.4f * power, Pool));
            int spots = (int)(9 + 8 * power);
            for (int i = 0; i < spots; i++)
            {
                double angle = _random.NextDouble() * Math.PI * 2;
                float radius = 0.3f + (float)_random.NextDouble() * 4.5f * Math.Min(1.4f, power);
                var offset = new Vector3((float)Math.Cos(angle) * radius, (float)Math.Sin(angle) * radius, 0f);
                _pending.Enqueue((at + offset, new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f),
                    0.5f + (float)_random.NextDouble() * 1.2f * power, Splat));
            }
            int trail = (int)(4 + 4 * power);
            for (int i = 1; i <= trail; i++)
            {
                var side = new Vector3(-way.Y, way.X, 0f) * ((float)_random.NextDouble() - 0.5f) * 0.8f;
                _pending.Enqueue((at + way * (i * 0.9f) + side, way, 0.6f + (float)_random.NextDouble() * 0.6f * power, Pool));
            }
            return _pending.Count - before;
        }

        /// <summary>Crea las manchas pendientes con un tope por fotograma.</summary>
        public void Update()
        {
            for (int i = 0; i < PerFrame && _pending.Count > 0; i++)
            {
                var stain = _pending.Dequeue();
                if (!Ground(stain.At, out float z)) continue;
                var way = stain.Way;
                if (way.LengthSquared() < 0.01f) way = new Vector3(0f, 1f, 0f);
                way.Normalize();
                int handle = Function.Call<int>(Hash.ADD_DECAL, stain.Type, stain.At.X, stain.At.Y, z + 0.02f,
                    0f, 0f, -1f, way.X, way.Y, 0f, stain.Size, stain.Size * 1.3f,
                    0.45f, 0.01f, 0.01f, 0.95f, Forever, 1f, false, false);
                _handles.Enqueue(handle);
                while (_handles.Count > MaxStains) Function.Call(Hash.REMOVE_DECAL, _handles.Dequeue());
            }
        }

        private static bool Ground(Vector3 at, out float z)
        {
            var result = new OutputArgument();
            bool found = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + 1.5f, result, false);
            z = found ? result.GetResult<float>() : at.Z;
            return found;
        }
    }
}
