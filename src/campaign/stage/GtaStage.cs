using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>El escenario real: reparte cada orden de la campaña a su especialista.</summary>
    internal sealed class GtaStage : IStage
    {
        private const int HoldSkipMs = 800;

        private readonly CastDirector _cast;
        private readonly HostileGroups _hostiles;
        private readonly CinemaCamera _camera = new CinemaCamera();
        private readonly CampaignScreen _screen = new CampaignScreen();
        private readonly CampaignSound _sound;
        private readonly PlayerStage _player;
        private const float MarkReach = 1.5f, ShiftRange = 40f;

        private readonly SpotSettler _settler;
        private Vector3? _mark;
        private Vector3 _shift;
        private int _holdSince, _askedAt;
        private bool _held;

        public GtaStage(CastDirector cast, HostileGroups hostiles, CampaignSound sound, PlayerStage player, SpotSettler settler)
        {
            _settler = settler;
            _cast = cast;
            _hostiles = hostiles;
            _sound = sound;
            _player = player;
        }

        public bool Has(string id) => _cast.Has(id);

        public bool Owns(GTA.Vehicle vehicle) => _cast.Owns(vehicle);

        public bool MusicBusy => _sound.Playing;

        public bool Dark => _screen.Dark;

        public bool TakeShot() => _camera.TakeShot();

        public void Update(Ped player)
        {
            _cast.Update(player);
            _hostiles.Update(player);
            _camera.Update();
        }

        public void Draw(Ped player) => _screen.Draw(player);

        public void Release()
        {
            _camera.Release();
            _screen.Clear();
            _hostiles.Clear();
            _cast.Clear();
            _sound.Dispose();
            _player.Release();
        }

        // ---- consultas
        public float Now => Game.GameTime / 1000f;

        public Spot Player
        {
            get { var p = Game.Player.Character.Position; return new Spot(p.X, p.Y, p.Z, Game.Player.Character.Heading); }
        }

        public bool PlayerIn(string vehicle)
        {
            var entry = _cast.Find(vehicle);
            if (entry == null || !entry.Exists) return false;
            var player = Game.Player.Character;
            if (player.CurrentVehicle == entry.Entity) return true;
            // Con conductor propio se sube de pasajero, sin quitarle el sitio.
            if (_cast.DrivenByCast(vehicle) && Pressed(entry.Entity.Position, "Pulsa ~INPUT_CONTEXT~ para subir", 5f))
                Function.Call(Hash.SET_PED_INTO_VEHICLE, player, entry.Entity, 0);
            return false;
        }

        public bool UsePressed(Spot at, string prompt, float radius) =>
            Pressed(CastDirector.Vec(at), "Pulsa ~INPUT_CONTEXT~ para " + prompt, radius);

        private bool Pressed(Vector3 at, string prompt, float radius)
        {
            var player = Game.Player.Character;
            // En plano y con margen de altura: los sitios son aproximados.
            float distance = player.Position.DistanceTo2D(at);
            if (distance > radius + 0.8f || System.Math.Abs(player.Position.Z - at.Z) > 6f || player.IsInVehicle()) return false;
            if (!Ui.InteractionArbiter.Claim("campana", Ui.InteractionArbiter.Service + 5, distance)) return false;
            _screen.Prompt(prompt, at + new Vector3(0f, 0f, 1.1f));
            return Ui.InteractInput.JustPressed;
        }

        public bool SkipRequested()
        {
            // En juego, A es también correr: no puede saltarse diálogos al huir.
            var runner = Game.Player.Character;
            if (!_screen.InScene && !runner.IsInVehicle() && (runner.IsRunning || runner.IsSprinting))
            {
                _holdSince = 0;
                return false;
            }
            bool down = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, (int)GTA.Control.FrontendAccept)
                || Function.Call<bool>(Hash.IS_CONTROL_PRESSED, 0, (int)GTA.Control.FrontendAccept);
            // Si nadie preguntaba, una pulsación anterior no cuenta.
            if (Game.GameTime - _askedAt > 250) _holdSince = 0;
            _askedAt = Game.GameTime;
            if (!down) { _holdSince = 0; _held = false; return false; }
            if (_holdSince == 0) _holdSince = Game.GameTime;
            if (_held || Game.GameTime - _holdSince < HoldSkipMs) return false;
            _held = true;
            return true;
        }

        public bool HostilesCleared(string group) => _hostiles.Cleared(group);

        public Spot WhereIs(string id)
        {
            var entry = _cast.Find(id);
            // Sin él, lejos: que ningún objetivo se cumpla solo.
            if (entry == null) return new Spot(0f, 0f, -1000f);
            var at = entry.Where;
            return new Spot(at.X, at.Y, at.Z);
        }

        public bool Exists(string id) => _cast.Find(id)?.Exists == true;

        public bool Inside(Spot at) => Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, at.X, at.Y, at.Z) != 0;

        public Spot Settle(Spot at)
        {
            var settled = _settler.Settle(CastDirector.Vec(at));
            return new Spot(settled.X, settled.Y, settled.Z, at.Heading);
        }

        // ---- reparto
        public void Actor(string id, Role role, Spot at, Act act) => _cast.Actor(id, role, at, act);

        public void Order(string id, Act act, Spot? to = null)
        {
            if (id == "player") _player.Act(act, to.HasValue ? CastDirector.Vec(to.Value) : (Vector3?)null);
            else _cast.Order(id, act, to);
        }

        public void Vehicle(string id, string model, Spot at) => _cast.Vehicle(id, model, at);

        public void Seat(string actor, string vehicle, int seat) => _cast.Seat(actor, vehicle, seat);

        public void Drive(string vehicle, Spot to, float speed) => _cast.Drive(vehicle, to, speed);

        public void Bring(string vehicle, Spot at) => _cast.Bring(vehicle, at);

        public void ForgetVehicles() => _cast.ForgetVehicles();

        public void Remove(string id) => _cast.Remove(id);

        public void Zombies(string group, Spot at, int count, float radius) => _hostiles.Add(group, false, at, count, radius);

        public void Guards(string group, Spot at, int count, float radius) => _hostiles.Add(group, true, at, count, radius);

        public void Kill(string group) => _hostiles.Kill(group);

        public void Prop(string id, string model, Spot at) => _cast.Prop(id, model, at);

        public void ClearCast()
        {
            _cast.Clear();
            _hostiles.Clear();
        }

        public void Capture(ResumeMark mark)
        {
            _cast.Capture(mark);
            _hostiles.Capture(mark);
        }

        public void Rebuild(ResumeMark mark)
        {
            _hostiles.Clear();
            foreach (var group in mark.Hostiles)
                _hostiles.Add(group.Id, group.Guards, group.At, group.Count, group.Radius);
            foreach (var vehicle in mark.Vehicles)
                if (vehicle.Id == mark.Riding) _cast.Bring(vehicle.Id, vehicle.At);
                else _cast.Park(vehicle.Id, vehicle.At);
            _cast.Mount(mark.Riding);
        }

        /// <summary>Se ha dado equipo: hay que guardar para que morir no lo pierda.</summary>
        public bool Granted;

        // ---- jugador y mundo
        public void Teleport(Spot at)
        {
            _player.Teleport(CastDirector.Vec(at));
            Game.Player.Character.Heading = at.Heading;
        }

        public void Clock(int hour) => Function.Call(Hash.SET_CLOCK_TIME, hour, 0, 0);

        public void Give(string item, int count)
        {
            _player.Give(item, count);
            Granted = true;
        }

        public void Arm(string weapon, int ammo)
        {
            _player.Arm(weapon, ammo);
            Granted = true;
        }

        public void PlayerAct(Act act) => _player.Act(act, null);

        // ---- presentación
        public void Objective(string text) => _screen.Objective = text;

        public void Marker(Spot? at) => _screen.Marker(at.HasValue ? CastDirector.Vec(at.Value) : (Vector3?)null);

        public void Notice(string text) => UltimoRefugio.Ui.Notices.Info("~y~" + text);

        public void Say(string lineId, string speaker, string text, float seconds)
        {
            _screen.Subtitle(speaker, text, seconds);
            _sound.Voice(lineId);
        }

        public void Sound(Cue cue, Spot? at = null) =>
            _sound.Cue(cue, at.HasValue ? CastDirector.Vec(at.Value) : Game.Player.Character.Position);

        public void Music(Mood mood) => _sound.Music(mood);

        public void SceneBegin(Spot? mark)
        {
            _screen.InScene = true;
            UltimoRefugio.Diagnostics.StuckLog.Trace("campaña: empieza cinemática");
            ActorMoves.Preload();
            var player = Game.Player.Character;
            if (player.IsInVehicle()) player.Task.ClearAllImmediately();
            _mark = null;
            _shift = Vector3.Zero;
            // El reparto tiene que existir antes del primer plano.
            if (!mark.HasValue) { _cast.Update(Game.Player.Character); return; }
            var at = CastDirector.Vec(mark.Value);
            if (player.Position.DistanceTo2D(at) > MarkReach) Teleport(mark.Value);
            // Los planos siguen al jugador: se desplazan lo mismo que él respecto a la marca.
            _mark = at;
            _shift = Game.Player.Character.Position - new Vector3(0f, 0f, 1f) - at;
            _cast.Update(Game.Player.Character);
        }

        public void SceneEnd()
        {
            _screen.InScene = false;
            _screen.ClearSubtitle();
            // Saltada a medias no puede dejar la pantalla en negro; quien la quiera así lo ordena después.
            _screen.Black(false, 500);
            _camera.Release();
            _mark = null;
            _shift = Vector3.Zero;
            Game.Player.Character.Task.ClearAll();
        }

        public void Camera(Spot from, Spot lookAt, float fov, Spot? moveTo = null, float seconds = 0f)
        {
            var look = CastDirector.Vec(lookAt);
            var shift = _mark.HasValue && look.DistanceTo(_mark.Value) < ShiftRange ? _shift : Vector3.Zero;
            _camera.Shot(CastDirector.Vec(from) + shift, look + shift, fov,
                moveTo.HasValue ? CastDirector.Vec(moveTo.Value) + shift : (Vector3?)null, seconds);
        }

        // Son posiciones reales: no se les suma el desplazamiento de la marca.
        public void Frame(string id, float fov, float distance, float height, string with = null)
        {
            var player = Game.Player.Character;
            _cast.Update(player);
            var subject = Subject(id, player);
            var lift = new Vector3(0f, 0f, 0.4f);
            var rise = new Vector3(0f, 0f, height);
            if (with == null)
            {
                var front = subject.Position + subject.ForwardVector * distance + subject.RightVector * 0.6f + rise;
                _camera.Shot(front, subject.Position + lift, fov, null, 0f);
                return;
            }
            var other = Subject(with, player);
            var middle = (subject.Position + other.Position) * 0.5f;
            var line = other.Position - subject.Position;
            line.Z = 0f;
            float gap = line.Length();
            var side = gap > 0.1f ? new Vector3(-line.Y, line.X, 0f) / gap : subject.ForwardVector;
            _camera.Shot(middle + side * System.Math.Max(distance, gap * 1.2f) + rise, middle + lift, fov, null, 0f);
        }

        // Si falta el personaje, se encuadra al jugador.
        private Entity Subject(string id, Ped player)
        {
            var entry = id == "player" ? null : _cast.Find(id);
            return entry != null && entry.Exists ? entry.Entity : player;
        }

        public void Follow(string id, float distance, float height) => _camera.Follow(_cast.Find(id)?.Entity, distance, height);

        public void Black(bool black, int ms) => _screen.Black(black, ms);

        public void Title(string title, string subtitle, float seconds) => _screen.Title(title, subtitle, seconds);

        public void Log(string text) => UltimoRefugio.Diagnostics.StuckLog.Trace("campaña: " + text);
    }
}
