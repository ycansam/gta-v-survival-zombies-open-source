using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Camps;
using UltimoRefugio.Config;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>La mini ciudad de una fortaleza.</summary>
    internal sealed class Town
    {
        private readonly StrongholdSettings.Stronghold _home;
        private TownBuilder _builder;
        private TownFolk _folk;
        private TownLights _lights;
        private bool _populated;

        public Town(StrongholdSettings.Stronghold home, Leader leader)
        {
            _home = home;
            Leader = leader;
        }

        public Leader Leader { get; }
        public Vector3 Center => _home.Center;
        public bool Started => _builder != null;

        public IEnumerable<Ped> People => _folk?.People ?? Enumerable.Empty<Ped>();
        public IEnumerable<Ped> Townsfolk => _folk?.Townsfolk ?? Enumerable.Empty<Ped>();
        public IEnumerable<Ped> Escorts => _folk?.Escorts ?? Enumerable.Empty<Ped>();
        public IEnumerable<(Stall Kind, Vector3 Front)> Stalls => _folk?.Stalls ?? Enumerable.Empty<(Stall, Vector3)>();

        public bool Army => _home.Army;
        public IEnumerable<Prop> Lookouts => _builder?.Lookouts ?? Enumerable.Empty<Prop>();

        /// <summary>Luces y fuegos; llamada de cada fotograma.</summary>
        public void Glow(Ped player) => _lights?.Draw(player);

        public void Begin(TownFrame frame, RelationshipGroup group, Action<string> log, IEnumerable<Footprint> blocked, TownMemory memory)
        {
            _folk = new TownFolk(frame, group, _home.Army, Leader);
            var lights = _lights = new TownLights(_home.Army, _home.Center, log);
            _builder = new TownBuilder(TownPlan.For(_home.Army), frame, lot =>
            {
                _folk.Settle(lot);
                lights.Add(lot, frame);
            }, log, blocked, memory, _home.Center);
            _populated = false;
        }

        public void Update()
        {
            if (!Started) return;
            _builder.Step();
            if (_builder.Done && !_populated)
            {
                _populated = true;
                _folk.Populate();
            }
            _folk.Update();
        }

        public void Demolish()
        {
            _builder?.Demolish();
            _folk?.Demolish();
            _lights?.Stop();
            _lights = null;
            _builder = null;
            _folk = null;
        }
    }
}
