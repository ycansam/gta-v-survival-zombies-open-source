using System;
using GTA.Native;

namespace UltimoRefugio.FirstPerson
{
    /// <summary>
    /// Único escritor de la inclinación de la cámara. Aplica solo la diferencia con el fotograma anterior, así el
    /// ratón y la palanca siguen mandando y al volver a cero la mirada queda donde estaba.
    /// </summary>
    internal sealed class PitchChannel
    {
        private float _applied;

        public void Set(float degrees)
        {
            float delta = degrees - _applied;
            if (Math.Abs(delta) < 0.001f) return;
            float pitch = Function.Call<float>(Hash.GET_GAMEPLAY_CAM_RELATIVE_PITCH);
            Function.Call(Hash.SET_GAMEPLAY_CAM_RELATIVE_PITCH, pitch + delta, 1f);
            _applied = degrees;
        }

        public void Release() => Set(0f);
    }
}
