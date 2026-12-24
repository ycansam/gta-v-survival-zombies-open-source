using System;
using System.Collections.Generic;
using UltimoRefugio.Campaign;

namespace CampaignSim
{
    /// <summary>Mundo de mentira: guarda el reparto y protesta si el guion usa algo que no existe.</summary>
    internal sealed class FakeStage : IStage
    {
        public readonly Dictionary<string, Spot> Cast = new Dictionary<string, Spot>();
        public readonly Dictionary<string, bool> Groups = new Dictionary<string, bool>();
        public readonly List<string> Errors;
        public readonly HashSet<string> Lines;
        public string Vehicle, Where = "";
        public bool Press, SkipPressed, SceneOpen, Dark;
        public float Time;
        public Spot Position;
        public int Mission;
        public bool FirstShot, HasObjective, HasMarker;
        public int Firearms;
        /// <summary>Equipo recibido: tras cargar o morir no puede faltar ni repetirse.</summary>
        public readonly Dictionary<string, int> Gear = new Dictionary<string, int>();
        public readonly HashSet<string> Seated = new HashSet<string>();
        public readonly List<(string Id, Spot At)> Vehicles = new List<(string, Spot)>();
        public readonly List<(string Id, Spot At)> Groupings = new List<(string, Spot)>();
        private readonly List<HostileMark> _hostiles = new List<HostileMark>();

        public FakeStage(List<string> errors, HashSet<string> lines)
        {
            Errors = errors;
            Lines = lines;
        }

        private void Need(string id, string use)
        {
            if (!Cast.ContainsKey(id)) Errors.Add($"{Where}: {use} de '{id}', que no existe");
        }

        public float Now => Time;
        public Spot Player => Position;
        public bool PlayerIn(string vehicle) { Need(vehicle, "subir"); return Vehicle == vehicle; }
        public bool UsePressed(Spot at, string prompt, float radius) => Press && Position.Distance(at) <= radius + 0.5f;
        public bool SkipRequested() => SkipPressed;
        public bool HostilesCleared(string group)
        {
            if (!Groups.ContainsKey(group)) { Errors.Add($"{Where}: grupo '{group}' que nadie ha creado"); return true; }
            return Groups[group];
        }
        public Spot WhereIs(string id) { Need(id, "posición"); return Cast.TryGetValue(id, out var at) ? at : Position; }
        public bool Exists(string id) => Cast.ContainsKey(id);
        public bool Inside(Spot at) => false;

        public Spot Settle(Spot at) => at;
        public void Actor(string id, Role role, Spot at, Act act) => Cast[id] = at;
        public void Order(string id, Act act, Spot? to = null)
        {
            if (id == "player") { if (to.HasValue) Position = to.Value; return; }
            Need(id, "orden");
            if (Seated.Contains(id)) Errors.Add($"{Where}: orden a '{id}', que está sentado");
        }
        void IStage.Vehicle(string id, string model, Spot at) { Vehicles.Add((id, at)); if (!Cast.ContainsKey(id)) Cast[id] = at; }
        public void Seat(string actor, string vehicle, int seat) { Need(actor, "asiento"); Need(vehicle, "asiento en"); Seated.Add(actor); }
        public void Drive(string vehicle, Spot to, float speed)
        {
            Need(vehicle, "conducir");
            if (speed <= 0f || !Cast.TryGetValue(vehicle, out var at)) return;
            float gap = at.Distance(to), move = Math.Min(gap, speed * 0.5f);
            if (gap > 0f) Cast[vehicle] = at.Off((to.X - at.X) / gap * move, (to.Y - at.Y) / gap * move, (to.Z - at.Z) / gap * move);
            if (Vehicle == vehicle) Position = Cast[vehicle];
        }
        public void Bring(string vehicle, Spot at) { Need(vehicle, "llevar"); if (Cast.ContainsKey(vehicle)) Cast[vehicle] = at; }
        public void Remove(string id) { Cast.Remove(id); Seated.Remove(id); }
        public void Zombies(string group, Spot at, int count, float radius) => Spawn(group, false, at, count, radius);
        public void Guards(string group, Spot at, int count, float radius) => Spawn(group, true, at, count, radius);
        private void Spawn(string group, bool guards, Spot at, int count, float radius)
        {
            Groups[group] = count <= 0;
            Groupings.Add((group, at));
            _hostiles.Add(new HostileMark { Id = group, Guards = guards, At = at, Count = count, Radius = radius });
        }
        public void Kill(string group) => Groups[group] = true;
        public void Prop(string id, string model, Spot at) => Cast[id] = at;
        public void ClearCast() { Cast.Clear(); Groups.Clear(); Seated.Clear(); _hostiles.Clear(); Vehicles.Clear(); Vehicle = null; }
        public void Capture(ResumeMark mark)
        {
            foreach (var v in Vehicles)
                if (Cast.TryGetValue(v.Id, out var at) && !mark.Vehicles.Exists(m => m.Id == v.Id))
                    mark.Vehicles.Add(new VehicleMark { Id = v.Id, At = at });
            mark.Riding = Vehicle != null && mark.Vehicles.Exists(m => m.Id == Vehicle) ? Vehicle : null;
            foreach (var group in _hostiles)
            {
                var left = group;
                if (Groups[group.Id]) left.Count = 0;
                mark.Hostiles.Add(left);
            }
        }
        public void Rebuild(ResumeMark mark)
        {
            Groups.Clear();
            _hostiles.Clear();
            foreach (var g in mark.Hostiles) Spawn(g.Id, g.Guards, g.At, g.Count, g.Radius);
            foreach (var v in mark.Vehicles)
                if (Cast.ContainsKey(v.Id)) Cast[v.Id] = v.At;
            Vehicle = mark.Riding;
        }

        public void Teleport(Spot at) { Position = at; Vehicle = null; }
        public void Clock(int hour) { }
        public void Give(string item, int count) => Receive(item, count);
        public void Arm(string weapon, int ammo)
        {
            if (weapon != "WEAPON_BAT" && weapon != "WEAPON_KNIFE") Firearms++;
            Receive(weapon, ammo);
        }
        public void Receive(string what, int count) => Gear[what] = Gear.TryGetValue(what, out int had) ? had + count : count;
        public void PlayerAct(Act act) { }

        public void Objective(string text) => HasObjective = !string.IsNullOrEmpty(text);
        public void Marker(Spot? at) => HasMarker = at.HasValue;
        public void Notice(string text) { }
        public void Say(string lineId, string speaker, string text, float seconds)
        {
            Lines.Add(lineId + "|" + text);
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(speaker)) Errors.Add($"{Where}: frase vacía {lineId}");
        }
        public void Sound(Cue cue, Spot? at = null) { }
        public void Music(Mood mood) { }
        public void SceneBegin(Spot? mark)
        {
            SceneOpen = FirstShot = true;
            if (mark.HasValue) Position = mark.Value;
        }
        public void SceneEnd() { SceneOpen = false; Dark = false; }
        public void Camera(Spot from, Spot lookAt, float fov, Spot? moveTo = null, float seconds = 0f)
        {
            if (!SceneOpen) Errors.Add($"{Where}: cámara fuera de una escena");
            if (FirstShot && Mission != 1 && Mission != 2 && Mission != 18 && lookAt.Flat(Position) > 6f)
                Errors.Add($"misión {Mission}: el primer plano mira a {lookAt.Flat(Position):0.0} m del jugador");
            FirstShot = false;
        }
        public void Frame(string id, float fov, float distance, float height, string with = null)
        {
            if (id != "player") Need(id, "encuadrar");
            if (with != null && with != "player") Need(with, "encuadrar");
            FirstShot = false;
        }
        public void Follow(string id, float distance, float height) => Need(id, "seguir con la cámara");
        public void Black(bool black, int ms) => Dark = black;
        public void Title(string title, string subtitle, float seconds) { }
        public void Log(string text) { }
    }
}
