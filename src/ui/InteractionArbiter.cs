using System.Collections.Generic;
using GTA;

namespace UltimoRefugio.Ui
{
    /// <summary>
    /// Deja un solo accionable activo a la vez. Cada fuente llama a <see cref="Claim"/> cada fotograma mientras su acción está al alcance;
    /// <see cref="Frame"/> (una vez por fotograma) elige el ganador entre lo registrado el fotograma anterior: mayor prioridad y, a igual
    /// prioridad, el más cercano, con 300 ms de histéresis. Solo el ganador dibuja su aviso y lee la entrada.
    /// Con el interruptor un_accionable=0 todo vale como antes (Claim siempre verdadero).
    /// </summary>
    internal static class InteractionArbiter
    {
        public const int Service = 90, Loot = 80, Door = 70, Vehicle = 60, RefugePoint = 40, Rest = 20, Nap = 10;
        private const int HysteresisMs = 300;

        private struct Candidate { public string Id; public int Priority; public float Distance; }

        private static readonly List<Candidate> Offers = new List<Candidate>();
        private static string _winner;
        private static int _since;

        public static bool Enabled => Diagnostics.Switches.On("un_accionable");

        /// <summary>Id del ganador actual (nulo si nadie).</summary>
        public static string Winner => Enabled ? _winner : null;

        /// <summary>Verdadero si este id puede actuar: es el ganador o no hay ninguno (o el árbitro está apagado).</summary>
        public static bool Allows(string id) => !UiModal.Active && (!Enabled || _winner == null || _winner == id);

        /// <summary>Registra un accionable disponible este fotograma. Devuelve si es el ganador (puede dibujar y leer la entrada).</summary>
        public static bool Claim(string id, int priority, float distance)
        {
            if (UiModal.Active) return false;
            if (!Enabled) return true;
            Offers.Add(new Candidate { Id = id, Priority = priority, Distance = distance });
            return _winner == id;
        }

        /// <summary>Una vez por fotograma, antes de que las fuentes se registren: resuelve con lo registrado en el anterior.</summary>
        public static void Frame()
        {
            if (!Enabled) { Offers.Clear(); _winner = null; return; }
            int best = -1, current = -1;
            for (int i = 0; i < Offers.Count; i++)
            {
                if (Offers[i].Id == _winner && (current < 0 || Offers[i].Distance < Offers[current].Distance)) current = i;
                if (best < 0 || Offers[i].Priority > Offers[best].Priority
                    || Offers[i].Priority == Offers[best].Priority && Offers[i].Distance < Offers[best].Distance) best = i;
            }
            if (best < 0) _winner = null;
            else if (current >= 0 && (Offers[best].Priority <= Offers[current].Priority && Game.GameTime - _since < HysteresisMs)) { }
            else if (_winner != Offers[best].Id) { _winner = Offers[best].Id; _since = Game.GameTime; }
            Offers.Clear();
        }
    }
}
