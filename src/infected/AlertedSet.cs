using System.Collections.Generic;
using GTA;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Infectados que ya saben que hay alguien dentro del vehículo del jugador (lo golpearon o lo tenían encima al apagar el motor,
    /// subir o tintar): ignoran el motor apagado y el tinte mientras el jugador siga en ese coche. Interruptor infectados_alertados.
    /// </summary>
    internal static class AlertedSet
    {
        /// <summary>Distancia a la que se les trata como presa mientras dura la alerta.</summary>
        public const float PreyRange = 25f;
        /// <summary>Si el jugador se aleja más que esto, se olvidan.</summary>
        public const float DropRange = 60f;
        /// <summary>Cerca de esta distancia lo "ven" y se renueva la alerta.</summary>
        public const float SeeRange = 8f;
        /// <summary>Estaba encima del coche al cambiar motor/tinte/subida: queda alertado.</summary>
        public const float TouchRange = 3f;
        /// <summary>Un alertado que golpea avisa a los vecinos a esta distancia.</summary>
        public const float DominoRange = 6f;
        /// <summary>Sin golpear ni verlo a SeeRange durante este tiempo, se desalerta.</summary>
        public const int ForgetMs = 25000;
        private const int TickMs = 250;

        private static readonly Dictionary<int, int> Last = new Dictionary<int, int>();
        private static readonly List<InfectedPed> Struck = new List<InfectedPed>();
        private static int _vehicle, _nextTick;
        private static bool _wasProtected, _logged;

        private static bool Enabled => Switches.On("infectados_alertados");

        /// <summary>¿Este infectado sigue alertado sobre el ocupante actual?</summary>
        public static bool Is(int infectedId) => Last.ContainsKey(infectedId);

        /// <summary>Un infectado ha golpeado al ocupante o a su coche.</summary>
        public static void Hit(InfectedPed hitter)
        {
            if (Enabled && _vehicle != 0) Struck.Add(hitter);
        }

        /// <summary>Mantenimiento de la memoria; se llama desde el ataque de la horda.</summary>
        public static void Maintain(IEnumerable<InfectedPed> members)
        {
            if (!Enabled) { Reset(); return; }
            int now = Game.GameTime;
            if (now < _nextTick) return;
            _nextTick = now + TickMs;
            var player = Game.Player.Character;
            int car = player.IsInVehicle() && player.CurrentVehicle != null && player.CurrentVehicle.Exists() ? player.CurrentVehicle.Handle : 0;
            if (car != _vehicle) { Reset(); _vehicle = car; }
            if (car == 0) return;
            var list = new List<InfectedPed>(members);
            bool prot = VehicleConcealment.Protective(player);
            bool change = prot && !_wasProtected;
            _wasProtected = prot;
            foreach (var m in list)
            {
                if (m.IsGone) { Last.Remove(m.Ped.Handle); continue; }
                int id = m.Ped.Handle;
                float d = m.Ped.Position.DistanceTo(player.Position);
                if (change && m.Target != null && m.Target.Handle == player.Handle && d <= TouchRange) Add(id, now);
                if (!Last.TryGetValue(id, out int at)) continue;
                if (d > DropRange || now - at > ForgetMs) Last.Remove(id);
                else if (d <= SeeRange) Last[id] = now;
            }
            foreach (var h in Struck)
            {
                if (h.IsGone) continue;
                Add(h.Ped.Handle, now);
                foreach (var m in list)
                    if (!m.IsGone && m != h && m.Ped.Position.DistanceTo(h.Ped.Position) <= DominoRange) Add(m.Ped.Handle, now);
            }
            Struck.Clear();
        }

        private static void Add(int id, int now)
        {
            if (!Last.ContainsKey(id) && !_logged)
            {
                _logged = true;
                Breadcrumb.Step($"infectados alertados: {id} sabe que hay alguien en el coche {_vehicle}");
            }
            Last[id] = now;
        }

        private static void Reset()
        {
            Last.Clear();
            Struck.Clear();
            _vehicle = 0;
            _wasProtected = false;
            _logged = false;
        }
    }
}
