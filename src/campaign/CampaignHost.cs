using System.Collections.Generic;
using GTA;
using UltimoRefugio.Campaign.Stage;

namespace UltimoRefugio.Campaign
{
    /// <summary>La cara de la campaña para el mod: cargar, guardar, actualizar y pintar.</summary>
    internal sealed class CampaignHost
    {
        private readonly GtaStage _stage;
        private readonly CampaignRunner _runner;

        public CampaignHost(GtaStage stage)
        {
            _stage = stage;
            _runner = new CampaignRunner(CampaignBook.Build(), stage);
            _runner.Changed += () => Dirty = true;
        }

        /// <summary>Hay que guardar la partida.</summary>
        public bool Dirty { get => _dirty || _stage.Granted; private set => _dirty = value; }
        private bool _dirty;

        public ResumeMark Mark => _runner.Mark;

        public bool Resume(ResumeMark mark) => _runner.Resume(mark);

        /// <summary>El paso leído de la partida que aún no se ha reanudado.</summary>
        public ResumeMark Loaded => _runner.Saved;

        /// <summary>Línea <c>campana_paso=</c> (si hay paso en curso) y la de vehículos ya limpiados.</summary>
        public IEnumerable<string> StepLines => _runner.Saved is ResumeMark saved
            ? new[] { ResumeMarkText.Line(saved), MissionRides.CleanedKey + "=1" }
            : new[] { MissionRides.CleanedKey + "=1" };

        /// <summary>Una cinemática ocupa la pantalla y los controles.</summary>
        public bool InScene => _runner.InScene;

        /// <summary>Pantalla en negro o escena: no se pinta el resto del mod.</summary>
        public bool Covering => _runner.InScene || _stage.Dark;

        /// <summary>Primera misión: todavía no hay apagón.</summary>
        public bool Prologue => _runner.Progress.Mission == 0;

        /// <summary>Verdadero una vez por cada plano nuevo de cámara.</summary>
        public bool TakeShot() => _stage.TakeShot();

        public bool Running => _runner.Progress.State == CampaignState.Running;

        public bool DogAvailable => _runner.DogAvailable && !_stage.Has("bruno");

        public bool MusicBusy => _stage.MusicBusy;

        public string SaveLine => _runner.Progress.SaveLine;

        public IReadOnlyList<Mission> Missions => _runner.Missions;

        public CampaignState State => _runner.Progress.State;

        public int MissionIndex => _runner.Progress.Mission;

        public string Objective => _runner.Objective;

        /// <param name="newGame">Partida sin nada guardado: la campaña empieza sola tras crear el personaje.</param>
        public void Load(Dictionary<string, string> data, bool newGame)
        {
            var progress = CampaignProgress.Parse(data.TryGetValue(CampaignProgress.Key, out var text) ? text : null);
            // Antes de que se lean los coches: las partidas con copias del vehículo de misión se quedan con uno.
            if (!newGame) MissionRides.Adopt(data, Game.GenerateHash);
            // Se marca ya: el mod escribe la partida nueva antes de que acabe la carga.
            if (newGame) progress.State = CampaignState.Waiting;
            _runner.Load(progress, newGame || !data.TryGetValue(ResumeMarkText.Key, out var step) ? null : ResumeMarkText.Parse(step));
        }

        /// <summary>Empezar (o repetir) la campaña en la partida actual.</summary>
        public void Start()
        {
            _stage.ForgetVehicles();
            _runner.Begin();
        }

        public void Skip() => _runner.Skip();

        /// <param name="ready">Mundo cargado y sin creador abierto.</param>
        public void Update(Ped player, bool ready)
        {
            if (!ready) return;
            _runner.Update();
            _stage.Update(player);
        }

        public void Saved()
        {
            Dirty = false;
            _stage.Granted = false;
        }

        public void Draw(Ped player) => _stage.Draw(player);

        public bool Owns(Vehicle vehicle) => _stage.Owns(vehicle);

        public void Clear() => _stage.Release();
    }
}
