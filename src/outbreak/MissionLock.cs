using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Scenario
{
    /// <summary>
    /// Solo historia: apaga los lanzadores de misiones y actividades del juego original, oculta sus blips y
    /// devuelve la carrera al jugador. Se desactiva con activas=1 en misiones.txt.
    /// </summary>
    internal sealed class MissionLock
    {
        private const int SweepEveryMs = 3000, MoveEveryMs = 250;
        private readonly string _configPath;
        private readonly HashSet<string> _announced = new HashSet<string>();
        private int _nextSweep, _nextMove;

        public MissionLock(string configPath) { _configPath = configPath; }

        public void Update(Ped player)
        {
            if (Function.Call<bool>(Hash.NETWORK_IS_SESSION_STARTED)) return;
            int now = Game.GameTime;
            if (now >= _nextSweep)
            {
                _nextSweep = now + SweepEveryMs;
                if (!Enabled()) return;
                TerminateScripts();
                // Sin eventos aleatorios originales (atracos, persecuciones, rescates).
                Function.Call(Hash.SET_RANDOM_EVENT_FLAG, false);
                HideBlips();
            }
            if (now >= _nextMove && Enabled()) { _nextMove = now + MoveEveryMs; FreeMovement(player); }
        }

        private bool _cached = true; private int _cachedAt = -10000;
        private bool Enabled()
        {
            if (Game.GameTime - _cachedAt < 2500) return _cached;
            _cachedAt = Game.GameTime;
            try
            {
                _cached = !(File.Exists(_configPath) && File.ReadAllText(_configPath).Replace(" ", "").Contains("activas=1"));
            }
            catch (IOException) { _cached = true; }
            return _cached;
        }

        private void TerminateScripts()
        {
            var killed = new List<string>();
            foreach (var name in MissionScripts.Terminate)
            {
                if (MissionScripts.IsProtected(name)) continue;
                int hash = Game.GenerateHash(name);
                if (Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, hash) <= 0) continue;
                Function.Call(Hash.TERMINATE_ALL_SCRIPTS_WITH_THIS_NAME, name);
                killed.Add(name);
                if (_announced.Add(name)) Breadcrumb.Step("misiones: termina " + name);
            }
            if (killed.Count == 0) return;
            StuckLog.Trace("misiones: terminados " + string.Join(", ", killed));
            // Un lanzador muerto a medias puede dejar la bandera de misión puesta y retirar el mod.
            Function.Call(Hash.SET_MISSION_FLAG, false);
        }

        private static void HideBlips()
        {
            foreach (int sprite in MissionScripts.BlipSprites)
            {
                int blip = Function.Call<int>(Hash.GET_FIRST_BLIP_INFO_ID, sprite);
                for (int guard = 0; guard < 64 && Function.Call<bool>(Hash.DOES_BLIP_EXIST, blip); guard++)
                {
                    Function.Call(Hash.SET_BLIP_DISPLAY, blip, 0);
                    blip = Function.Call<int>(Hash.GET_NEXT_BLIP_INFO_ID, sprite);
                }
            }
        }

        // Interiores y tiendas pueden dejar al personaje solo andando: se devuelve el máximo de movimiento.
        private static void FreeMovement(Ped player)
        {
            if (player == null || !player.Exists() || player.IsDead || player.IsInVehicle() || player.IsRagdoll) return;
            if (Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, player)) return;
            if (player.Health < player.MaxHealth * 0.25f) return;
            Function.Call(Hash.SET_PED_MAX_MOVE_BLEND_RATIO, player, 3.0f);
            Function.Call(Hash.SET_PLAYER_SPRINT, Game.Player, true);
            Function.Call(Hash.ENABLE_CONTROL_ACTION, 0, (int)GTA.Control.Sprint, true);
        }
    }
}
