using System;
using System.Collections.Generic;

namespace UltimoRefugio.Campaign
{
    /// <summary>Un plano de cinemática: lo que se ordena al empezar y cuánto dura.</summary>
    internal sealed class Beat
    {
        public float Seconds;
        public Action<IStage> Play;
    }

    /// <summary>
    /// Cinemática por planos. Se puede saltar entera: no deja nada pendiente porque el estado del mundo
    /// lo fijan los pasos de orden que van después.
    /// </summary>
    internal sealed class Scene : Step
    {
        public readonly List<Beat> Beats = new List<Beat>();
        private int _index;
        private float _until, _earliestSkip;

        public Scene Shot(float seconds, Action<IStage> play)
        {
            Beats.Add(new Beat { Seconds = seconds, Play = play });
            return this;
        }

        public override void Enter(IStage stage)
        {
            stage.Objective(null);
            stage.Marker(null);
            stage.SceneBegin(Mark);
            _index = -1;
            _until = stage.Now;
            _earliestSkip = stage.Now + 1f;
        }

        public override bool Update(IStage stage)
        {
            bool skip = stage.Now >= _earliestSkip && stage.SkipRequested();
            if (!skip && stage.Now < _until) return false;
            if (skip || ++_index >= Beats.Count)
            {
                stage.SceneEnd();
                return true;
            }
            var beat = Beats[_index];
            _until = stage.Now + beat.Seconds;
            beat.Play(stage);
            return false;
        }
    }
}
