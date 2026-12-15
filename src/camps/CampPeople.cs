using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Camps
{
    /// <summary>Quienes no cupieron todavía: se vuelve a intentar uno cada poco.</summary>
    internal sealed class Latecomers
    {
        private const int EveryMs = 1500;
        private readonly Queue<Func<bool>> _waiting = new Queue<Func<bool>>();
        private int _nextAt;

        public void Try(Func<bool> arrive)
        {
            if (!arrive()) _waiting.Enqueue(arrive);
        }

        public void Update()
        {
            if (_waiting.Count == 0 || Game.GameTime < _nextAt) return;
            _nextAt = Game.GameTime + EveryMs;
            Try(_waiting.Dequeue());
        }

        public void Forget() => _waiting.Clear();
    }

    internal static class CampPeople
    {
        private static readonly string[] Settlers =
        {
            "a_m_m_hillbilly_01", "a_m_m_salton_01", "a_f_m_salton_01", "a_m_y_salton_01", "a_m_m_farmer_01",
            "a_f_y_hippie_01", "a_m_m_tramp_01", "a_f_m_tramp_01", "a_m_m_rurmeth_01", "a_f_y_rurmeth_01",
            "a_m_m_afriamer_01", "a_m_y_mexthug_01", "a_m_m_eastsa_01", "a_f_m_eastsa_01",
        };

        public static string Settler() => Settlers[Spawn.Next(0, Settlers.Length)];

        /// <summary>Nulo si no cabe más gente, el modelo no carga o el jugador está encima.</summary>
        public static Ped Create(string name, Vector3 at, bool essential = false)
        {
            if (!essential && !Pools.PedRoom || at.DistanceTo(Game.Player.Character.Position) < 3f) return null;
            var model = new Model(name);
            if (!model.IsValid || !model.Request(1000)) return null;
            var ped = World.CreatePed(model, at);
            model.MarkAsNoLongerNeeded();
            if (ped == null) return null;
            Pools.AddPed();
            ped.IsPersistent = true;
            return ped;
        }
    }
}
