using GTA;
using GTA.UI;
using UltimoRefugio.Infected;
using UltimoRefugio.Saves;
using UltimoRefugio.Saves.Loading;

namespace UltimoRefugio
{
    /// <summary>Carga de la partida, en el orden que fija <see cref="LoadPipeline"/>.</summary>
    internal sealed partial class Survival
    {
        /// <param name="resume">Solo al entrar al juego: devuelve al jugador a donde guardó.</param>
        public void Start(Ped player, bool resume, GTA.Math.Vector3? diedAt = null, Campaign.ResumeMark mission = null,
            Resources.ReviveNeeds revive = Resources.ReviveNeeds.Floor)
        {
            bool afterDeath = diedAt.HasValue;
            _diedAt = diedAt;
            System.Collections.Generic.Dictionary<string, string> data = null;
            string ride = null;
            int seed = 0;
            var load = new LoadPipeline(Diagnostics.StuckLog.Trace);

            load.Add(LoadPhase.Lectura, () =>
            {
                _save.Migrate();
                data = _save.Read();
                // Partida sin nada escrito: es nueva y la campaña empieza sola.
                _campaign.Load(data, data.Count == 0);
                // Antes de que la campaña se quede con el vehículo de la misión.
                ride = PlayerSnapshot.RideOf(data);
                // Muerto en plena misión: se vuelve donde empezó el paso, no donde se guardó.
                if (_campaign.Resume(mission)) PlayerSnapshot.MoveTo(data, mission);
                else PlayerSnapshot.TakeRide(data, _campaign.Loaded, resume);
                // Antes de vestir y restaurar nada: en una partida nueva no se hereda lo de la anterior.
                if (data.Count == 0) UltimoRefugio.Saves.FreshStart.Apply(player);
                // Partida nueva: no hereda las muertes de la que ocupara antes esa carpeta de mundo.
                if (data.Count == 0 && !afterDeath) _relief.Clear();
                // La semilla fija cómo es el mundo de esta partida.
                seed = SaveFile.Number(data, "seed", 0);
                // Si cambian las reglas del mundo se reparte de nuevo; el progreso se conserva.
                if (SaveFile.Number(data, "world", 0) != WorldVersion)
                {
                    seed = 0;
                    foreach (var key in System.Linq.Enumerable.ToList(System.Linq.Enumerable.Concat(
                                 new[] { "cars", "incar", "mycar", "props", "gone", "spent", "censo", VehicleUpgradesKey },
                                 System.Linq.Enumerable.Where(data.Keys, k => k.StartsWith("stash:")))))
                        data.Remove(key);
                }
                LootReset.Apply(data);
                _forgotten.Seed = seed != 0 ? seed : System.Environment.TickCount | 1;
            });

            // Nada genera mientras tanto: los generadores solo corren desde Update, que espera a _ready.
            load.Add(LoadPhase.PararGeneradores, () =>
            {
                _ready = false;
                _loading.Cancel();
            });

            load.Add(LoadPhase.Limpieza, () =>
            {
                _dockPosts.Clear();
                _banditBlips.Clear();
                _noiseRadar.Clear();
                _sightRadar.Clear();
                _zombieBlips.Clear();
                _dockBlips.Clear();
                Diagnostics.StuckLog.Add(Game.Player.Character.Position, $"muelles: {Convoys.DockBlips.Purge()} iconos huérfanos de recargas anteriores borrados");
            });

            // Todos los registros antes de mover al jugador: hace falta saber qué había alrededor.
            load.Add(LoadPhase.Vehiculos, () =>
            {
                _personal.Load(data);
                _upgrades.Load(data);
                _storage.Load(data);
                _cars.Load(SaveFile.List(data, "cars"), SaveFile.List(data, "cerca"));
                _layout.Load(SaveFile.List(data, "gone"));
                Scenario.ScenicCars.Restore(SaveFile.List(data, "spent"));
                _moved.ForgetProps();
                _moved.LoadProps(SaveFile.List(data, "props"));
                _blockades.Load(_forgotten.Seed);
                Convoys.Convoy.HasDock = (route, side) => _docks.Pick(route, side) != null;
                _docks.Load(_forgotten.Seed);
            });

            load.Add(LoadPhase.Jugador, () =>
            {
                UltimoRefugio.Diagnostics.StuckLog.Trace("jugador: inventario");
                GameLoader.Load(data, _inventory, _needs, _community, _refuge, _nests);
                UltimoRefugio.Diagnostics.StuckLog.Trace("jugador: perro");
                _dog.Load(data);
                _snapshot.Keep(data);
                if (afterDeath) Revive(revive);
                // Sin personaje elegido (partida nueva) se abre el creador al terminar la carga.
                _chooseLook = !_look.Load(data.TryGetValue("look", out var saved) ? saved : null);
                UltimoRefugio.Diagnostics.StuckLog.Trace("jugador: vestir");
                if (!_chooseLook) _wardrobe.Wear(_look);
                UltimoRefugio.Diagnostics.StuckLog.Trace("jugador: mochila puesta");
                player = Game.Player.Character;
                _packGear.Restore(data.TryGetValue("pack", out var worn) ? worn : null, player);
                if (resume)
                {
                    // En negro antes de mover al jugador, para que no se vea el salto.
                    Screen.FadeOut(300);
                    UltimoRefugio.Diagnostics.StuckLog.Trace("jugador: fundido");
                    Script.Wait(350);
                    UltimoRefugio.Diagnostics.StuckLog.Trace("jugador: colocar");
                    string elsewhere = Memory.SceneRules.CreatedElsewhere(ride, data.ContainsKey("vehicle"));
                    _snapshot.Restore(player, data, at => RaiseScene(at, elsewhere));
                    if (afterDeath) Game.Player.Character.Health = Game.Player.Character.MaxHealth;
                }
                UltimoRefugio.Diagnostics.StuckLog.Trace("jugador: manchas y ropero");
                UltimoRefugio.Bag.Clothing.GarmentStains.Load(SaveFile.List(data, "ropa_sangre"));
                _closet.Load(SaveFile.List(data, "ropa"), SaveFile.List(data, "puesto"), Game.Player.Character);
                UltimoRefugio.Diagnostics.StuckLog.Trace("jugador: enganchar coche");
                _cars.Attach(_snapshot.RideId);
                UltimoRefugio.Diagnostics.StuckLog.Trace("jugador: fin");
            });

            load.Add(LoadPhase.Infectados, () =>
            {
                _population.Load(_forgotten.Seed, data.TryGetValue("censo", out var census) ? census : null);
                _indoorHorde.Restore(SaveFile.List(data, "interiores_pob"));
                _models.Preload();
                RestoreActors(data);
            });

            load.Add(LoadPhase.Objetos, () =>
            {
                _worldWeapons.Restore(SaveFile.List(data, "drops"));
                _worldItems.Restore(SaveFile.List(data, "items"));
                _corpses.Restore(SaveFile.List(data, "corpses"));
                _areaLoot.Restore(SaveFile.List(data, "cells"), SaveFile.List(data, "raros"));
                _bunkers.Restore(SaveFile.List(data, "bunkers"));
                _scavenging.Restore(SaveFile.List(data, "looted"));
                _enterables.Restore(data);
                _interiorLootState.Restore(SaveFile.List(data, "interiores"));
                _containerStore.Load(data);
                _stories.Load(SaveFile.List(data, "unicos"));
                _supplies.Load(SaveFile.List(data, "suceso"), SaveFile.List(data, "sucesocaja"));
            });

            load.Add(LoadPhase.Mundo, () =>
            {
                _outposts.Mark();
                _refugees.Mark();
                _people.Mark();
                _talk.Restore(SaveFile.List(data, "favors"));
                _talk.RestoreHeard(SaveFile.List(data, "favors_heard"));
                _people.Restore(SaveFile.List(data, "people"));
                _outposts.Restore(SaveFile.List(data, "losses"));
                _fuel.Restore(SaveFile.List(data, "gas"));
                _refugees.Restore(SaveFile.List(data, "services"));
                _fuel.Mark();
                Diagnostics.Discovery.Restore(SaveFile.List(data, "found"));
                _bunkers.Mark();
                _scavenging.Mark();
                _nests.Mark();
                _strongholds.Restore(System.Linq.Enumerable.ToList(SaveFile.List(data, "bandos")));
                _strongholds.Mark();
                _rescue.Restore(SaveFile.List(data, "socorro"));
            });

            load.Add(LoadPhase.Reactivar, () =>
            {
                // Una partida recién creada se guarda enseguida para no perder su reparto.
                _nextAutosave = Game.GameTime + (seed == 0 ? 15000 : AutosaveMs);
                // Se llena la zona con la pantalla en negro para que nada aparezca a la vista.
                _loading.Begin();
                // Partida sin semilla (nueva o antigua): se apunta ya para que no cambie.
                if (seed == 0) Persist();
                _ready = true;
                TraceWorld("cargado");
                Diagnostics.StuckLog.Trace($"guardado: cargado resume={resume} objetos={SaveFile.List(data, "slots").Length} " +
                    $"armas guardadas={SaveFile.List(data, "weapons").Length} en mano={PlayerSnapshot.Weapons(Game.Player.Character).Count}");
                UltimoRefugio.Ui.Notices.Info($"Último Refugio. {UltimoRefugio.Ui.InputGlyphs.Interact} actuar. Ayuda y controles: {UltimoRefugio.Config.Controls.Name(UltimoRefugio.Config.Controls.Menu)} o cruceta arriba.");
            });

            load.Run();
        }

        /// <summary>Si ahora mismo se está muriendo de hambre o de sed.</summary>
        public bool Starving => _needs.Food <= 0f || _needs.Water <= 0f;

        private void Revive(Resources.ReviveNeeds revive)
        {
            if (revive == Resources.ReviveNeeds.Saved) return;
            float floor = revive == Resources.ReviveNeeds.Full ? 100f : Revived;
            _needs.Food = System.Math.Max(_needs.Food, floor);
            _needs.Water = System.Math.Max(_needs.Water, floor);
        }

        private const string VehicleUpgradesKey = UltimoRefugio.Vehicles.VehicleUpgrades.Key;
    }
}
