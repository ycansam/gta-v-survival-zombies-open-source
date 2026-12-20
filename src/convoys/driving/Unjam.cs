using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// El por si acaso: si el camión sigue sin moverse tras todo lo demás, escala sin importar el realismo.
    /// 1) más potencia y empujón; 2) suelta lo fijo que tiene delante (dinámico y ligero, nunca se borra); 3) quita lo que estorba o, si nadie mira, se retira.
    /// </summary>
    internal sealed class Unjam
    {
        private const float Still = 0.4f, Moving = 2f, Shove = 5f, Reach = 16f, Unseen = 120f, Nothing = 25f;
        private const int FreeMs = 1500, ShoveMs = 500, ScanMs = 1000, BoostMs = 10000, GapMs = 500, NudgeMs = 1500;
        // Con algo delante hay más paciencia; sin nada delante, un camión parado es un fallo.
        private static readonly int[] Slow = { 4000, 7000, 11000 }, Quick = { 2500, 5000, 8000 };

        private readonly Vehicle _truck, _trailer;
        private const int MaxShoves = 4, BackEveryMs = 8000;
        private int _shoves, _backAt, _pausedUntil;
        private bool _aligned, _clear;
        private int _stillSince, _movingSince, _shoveAt, _scanAt, _boostUntil, _last, _insistUntil, _nudgeAt;
        private bool _boosted;

        public Unjam(Vehicle truck, Vehicle trailer)
        {
            _truck = truck;
            _trailer = trailer;
        }

        /// <summary>0 normal; 1 potencia; 2 atraviesa; 3 despeja.</summary>
        public int Level { get; private set; }

        /// <summary>Nada ha servido y nadie lo ve: que vuelva a ser un punto en el mapa.</summary>
        public bool GiveUp { get; private set; }

        /// <summary>La conducción debe volver a darle la orden: lleva rato parado sin nada delante.</summary>
        public bool Nudge { get; private set; }

        /// <summary>Los empujones no bastan: que pruebe a echarse atrás y coger otro ángulo.</summary>
        public bool Back { get; private set; }

        /// <summary>Parado a propósito durante un rato (arranque, media vuelta).</summary>
        public void Pause(int ms) => _pausedUntil = System.Math.Max(_pausedUntil, Game.GameTime + ms);

        /// <summary>Durante un rato se actúa rápido aunque haya algo delante (ya se probó esperar).</summary>
        public void Insist(int ms) => _insistUntil = Game.GameTime + ms;

        /// <param name="recovering">Está dando marcha atrás: eso ya es una solución en marcha.</param>
        /// <param name="intentional">Parado a propósito (esperando una ruta nueva).</param>
        /// <param name="clearAhead">Metros libres por delante por la carretera.</param>
        public void Update(bool recovering, bool intentional, float clearAhead, bool aligned)
        {
            int now = Game.GameTime;
            Nudge = false;
            Back = false;
            _aligned = aligned;
            _clear = clearAhead > Nothing;
            // Si no se ha llamado en un rato (parada, descarga), la cuenta empieza de nuevo.
            if (now - _last > GapMs)
            {
                _stillSince = 0;
                Reset();
            }
            _last = now;
            float speed = _truck.Speed;
            if (speed > Moving)
            {
                if (_movingSince == 0) _movingSince = now;
                if (now - _movingSince > FreeMs) Reset();
            }
            else _movingSince = 0;
            if (recovering || intentional || now < _pausedUntil || speed > Still)
            {
                _stillSince = 0;
                if (Level == 0) return;
            }
            else if (_stillSince == 0) _stillSince = now;
            int stuck = _stillSince == 0 ? 0 : now - _stillSince;
            var at = clearAhead > Nothing || now < _insistUntil ? Quick : Slow;
            // Primero, repetir la orden: muchas veces la tarea del juego simplemente se ha acabado.
            if (clearAhead > Nothing && stuck >= NudgeMs && now >= _nudgeAt)
            {
                _nudgeAt = now + 3000;
                Nudge = true;
            }
            if (stuck >= at[2]) Level = 3;
            else if (stuck >= at[1]) Level = System.Math.Max(Level, 2);
            else if (stuck >= at[0]) Level = System.Math.Max(Level, 1);
            if (Level >= 1) Boost(now);
            if (Level >= 1) Soften(now);
            if (Level >= 3) Clear();
        }

        private void Boost(int now)
        {
            if (!_boosted)
            {
                _boosted = true;
                Function.Call(Hash.SET_VEHICLE_CHEAT_POWER_INCREASE, _truck, 1.6f);
                _truck.EngineTorqueMultiplier = 1.4f;
                _boostUntil = now + BoostMs;
            }
            if (now < _shoveAt || _truck.Speed > Moving) return;
            // Empujar solo hacia donde va la ruta, y sin insistir: tras unos empujones se prueba otro ángulo.
            if (!_aligned || _shoves >= MaxShoves)
            {
                if (now >= _backAt)
                {
                    _backAt = now + BackEveryMs;
                    _shoves = 0;
                    Back = true;
                }
                return;
            }
            _shoves++;
            _shoveAt = now + ShoveMs * 2;
            Function.Call(Hash.SET_VEHICLE_FORWARD_SPEED, _truck, Shove);
        }

        // Lo fijo que hay delante se vuelve dinámico y ligero (no se borra ni se atraviesa); se devuelve a su sitio al alejarse el jugador.
        private void Soften(int now)
        {
            if (now < _scanAt) return;
            _scanAt = now + ScanMs;
            Loosen.Ahead(_truck, _trailer);
        }

        /// <summary>Suelta ya lo que estorba delante (lo usa el árbitro cuando una maniobra no sale del sitio).</summary>
        public void SoftenNow()
        {
            _scanAt = 0;
            Soften(Game.GameTime);
        }

        // Tercer nivel: lo que bloquea el camino NUNCA se borra (ni coches ni objetos); si no hay manera y nadie mira, el convoy se retira.
        private void Clear()
        {
            if (!_truck.IsOnScreen && _truck.Position.DistanceTo(Game.Player.Character.Position) > Unseen) GiveUp = true;
        }

        private bool Other(Entity entity) => entity.Handle != _truck.Handle && (_trailer == null || entity.Handle != _trailer.Handle);

        /// <summary>Quita lo que se haya puesto de más (potencia, empujones) y vuelve a contar.</summary>
        public void Cancel() => Reset();

        private void Reset()
        {
            if (Level == 0 && !_boosted) return;
            Level = 0;
            _shoves = 0;
            _stillSince = 0;
            if (!_boosted) return;
            _boosted = false;
            Function.Call(Hash.SET_VEHICLE_CHEAT_POWER_INCREASE, _truck, 1f);
            _truck.EngineTorqueMultiplier = 1f;
        }
    }
}
