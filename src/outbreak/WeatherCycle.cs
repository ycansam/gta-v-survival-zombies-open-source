using System;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Scenario
{
    /// <summary>El tiempo de la partida: a menudo despejado; el resto, cubierto, lloviendo o con tormenta.</summary>
    internal sealed class WeatherCycle
    {
        // Nombre del juego y probabilidad (suman 100). Para cambiar el ambiente basta con tocar esta tabla.
        private static readonly (string Name, int Chance)[] Table =
        {
            ("EXTRASUNNY", 40),
            ("OVERCAST", 18),
            ("RAIN", 16),
            ("THUNDER", 12),
            ("CLOUDS", 8),
            ("SMOG", 3),
            ("FOGGY", 3),
        };

        // Minutos reales que dura cada tiempo y segundos que tarda en llegar.
        private const int MinMinutes = 8, MaxMinutes = 16;
        private const float Transition = 45f;

        private readonly Random _random = new Random();
        private int _nextChange;

        /// <summary>Se puede llamar a menudo: solo actúa cuando toca cambiar.</summary>
        public void Update()
        {
            if (Game.GameTime < _nextChange) return;
            // El primero entra de golpe, todavía tras la carga; los demás, poco a poco.
            bool first = _nextChange == 0;
            _nextChange = Game.GameTime + _random.Next(MinMinutes, MaxMinutes + 1) * 60000;
            string weather = Pick();
            if (first) Function.Call(Hash.SET_WEATHER_TYPE_NOW_PERSIST, weather);
            else Function.Call(Hash.SET_WEATHER_TYPE_OVERTIME_PERSIST, weather, Transition);
            StormCover.Set(weather);
            UltimoRefugio.Diagnostics.StuckLog.Trace("tiempo: " + weather);
        }

        public void Restore()
        {
            _nextChange = 0;
            StormCover.Set(null);
            Function.Call(Hash.CLEAR_WEATHER_TYPE_PERSIST);
        }

        private string Pick()
        {
            int roll = _random.Next(100);
            foreach (var (name, chance) in Table)
                if ((roll -= chance) < 0) return name;
            return Table[0].Name;
        }
    }
}
