using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Infected;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events
{
    /// <summary>
    /// La cría de un nido: mientras quede un criador, cada baja se repone al instante. Lleva la cuenta de los suyos,
    /// así que solo repone muertes, nunca a quien se retira por otra causa.
    /// </summary>
    internal sealed class NestBrood
    {
        private const int BirthMs = 7000, ReplacedPerFrame = 3;
        private static readonly int StartBrood = DensitySettings.Increased(DensitySettings.Reduced(18)),
            MaxBrood = DensitySettings.Increased(DensitySettings.Reduced(26));
        private const float BroodRadius = 25f, TooClose = 35f;
        // La boca del nido, y a dónde se aparta la salida si el jugador está encima.
        private const float MouthMin = 0.5f, MouthMax = 2f, PlayerClear = 4f, Aside = 3f;
        // Al retirar el nido, los suyos así de lejos y sin verse se borran; el resto queda suelto.
        private const float Gone = 150f;

        private readonly Vector3 _position;
        private readonly Horde _horde;
        private readonly List<InfectedPed> _members = new List<InfectedPed>();
        private int _nextBirth, _pending, _owed;
        private bool _populated;

        public NestBrood(Vector3 position, Horde horde)
        {
            _position = position;
            _horde = horde;
        }

        /// <summary>Cada fotograma: anota las bajas y saca los relevos por la boca del nido.</summary>
        public void Replace(Ped player, bool breeding)
        {
            if (!breeding)
            {
                Release();
                return;
            }
            for (int i = _members.Count - 1; i >= 0; i--)
            {
                var ped = _members[i].Ped;
                if (ped.Exists() && !ped.IsDead) continue;
                // Si ya no existe lo ha retirado otro: no es una baja.
                if (ped.Exists()) _owed++;
                _members[i].Nested = false;
                _members.RemoveAt(i);
            }
            // Sin los topes de la horda, solo el del juego; la deuda nunca pasa del tamaño de la cría.
            for (int n = 0; n < ReplacedPerFrame && _owed > 0 && Pools.PedRoom; n++)
            {
                if (!Birth(Mouth(player), false)) return;
                _owed--;
            }
        }

        /// <summary>La cría inicial sale de una en una; después crece solo cuando no se mira, hasta su tope.</summary>
        public void Breed(Ped player)
        {
            if (!Pools.HordeRoom || Game.GameTime < _nextBirth) return;
            bool unseen = player.Position.DistanceTo(_position) > TooClose
                && !Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, _position.X, _position.Y, _position.Z + 1f, 3f);
            if (!_populated)
            {
                // De lejos no importa que se vea: aún no se distinguen apareciendo.
                if (!unseen && player.Position.DistanceTo(_position) < 120f) return;
                int target = Scenario.Zones.Eased(StartBrood, _position);
                Adopt(target);
                _pending = Math.Max(0, target - _members.Count);
                _populated = true;
            }
            if (_pending > 0)
            {
                _pending--;
                _nextBirth = Game.GameTime + NestSettings.BirthStepMs;
                Birth(Spawn.Around(_position, 3f, BroodRadius), Spawn.Next(0, 100) < 60);
                return;
            }
            if (!unseen || _members.Count + _owed >= Scenario.Zones.Eased(MaxBrood, _position)) return;
            _nextBirth = Game.GameTime + BirthMs;
            Birth(Mouth(player), Spawn.Next(0, 100) < 60);
        }

        /// <summary>Dejan de ser del nido: no se reponen y vuelven a las reglas normales de la horda.</summary>
        public void Release()
        {
            foreach (var member in _members) member.Nested = false;
            _members.Clear();
            _pending = _owed = 0;
        }

        /// <summary>El nido se retira por distancia: al volver criará de nuevo, así que no deja copias atrás.</summary>
        public void Withdraw(Ped player)
        {
            foreach (var member in _members)
            {
                var ped = member.Ped;
                if (ped.Exists() && !ped.IsDead && !ped.IsOnScreen && member.Target == null
                    && ped.Position.DistanceTo(player.Position) > Gone) _horde.Remove(ped);
            }
            Release();
        }

        // Los que ya rondan el nido cuentan como suyos: no se duplica la zona.
        private void Adopt(int limit)
        {
            foreach (var member in _horde.Members.Where(m => !m.IsGone && !m.Kind.IsBreeder && !m.Nested
                         && m.Ped.Position.DistanceTo(_position) < BroodRadius).Take(limit).ToList())
                Join(member);
        }

        private void Join(InfectedPed member)
        {
            member.Nested = true;
            _members.Add(member);
        }

        private Vector3 Mouth(Ped player)
        {
            var point = Spawn.Around(_position, MouthMin, MouthMax);
            if (point.DistanceTo2D(player.Position) >= PlayerClear) return point;
            var away = _position - player.Position;
            away.Z = 0f;
            return away.LengthSquared() < 0.1f ? _position + new Vector3(Aside, 0f, 0f) : _position + away.Normalized * Aside;
        }

        private bool Birth(Vector3 near, bool dormant)
        {
            if (!Spawn.Ground(near, out var point) || Math.Abs(point.Z - _position.Z) > 3f) point = _position;
            var ped = World.CreateRandomPed(point);
            if (ped == null) return false;
            Pools.AddPed();
            Join(_horde.Add(ped, null, dormant));
            return true;
        }
    }
}
