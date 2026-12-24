using System;
using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Saves.Loading
{
    /// <summary>El orden en que se carga una partida: es el de esta enumeración, se apunte como se apunte.</summary>
    internal enum LoadPhase
    {
        Lectura, PararGeneradores, Limpieza, Vehiculos, Jugador, Infectados, Objetos, Mundo, Reactivar,
    }

    /// <summary>Carga por fases. Los generadores solo vuelven a correr al terminar la última.</summary>
    internal sealed class LoadPipeline
    {
        private readonly Dictionary<LoadPhase, List<Action>> _steps = new Dictionary<LoadPhase, List<Action>>();
        private readonly Action<string> _trace;

        public LoadPipeline(Action<string> trace) => _trace = trace;

        public LoadPipeline Add(LoadPhase phase, Action step)
        {
            if (!_steps.TryGetValue(phase, out var list)) _steps[phase] = list = new List<Action>();
            list.Add(step);
            return this;
        }

        public void Run()
        {
            foreach (var phase in _steps.Keys.OrderBy(p => p).ToList())
            {
                _trace("carga de partida: " + phase);
                foreach (var step in _steps[phase]) step();
            }
        }
    }
}
