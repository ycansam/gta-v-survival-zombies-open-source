using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Convoys
{
    /// <summary>Lo que se ve encima de un remolque abierto: gente sentada o cajas.</summary>
    internal sealed class Freight
    {
        private const string Sit = "amb@world_human_picnic@male@base";
        // Altura de la plataforma sobre lo más bajo del remolque.
        private const float Bed = 1.25f;
        public static readonly string[] Crates = { "prop_mil_crate_01", "prop_mil_crate_02", "prop_box_wood05a" };

        private readonly List<Entity> _items = new List<Entity>();
        private readonly List<Ped> _riders = new List<Ped>();
        private bool _seated;

        // La carga se coloca cuando el remolque ya tiene colisión: recién creado, el rayo no encuentra la cubierta y la carga quedaba por debajo.
        private Load _load;
        private Vehicle _trailer;
        private RelationshipGroup _group;
        private int _since, _seatedAt;
        private bool _pending, _corrected;
        private readonly Dictionary<int, Vector3> _spots = new Dictionary<int, Vector3>();

        public void Fill(Load load, Vehicle trailer, RelationshipGroup group)
        {
            if (load == Load.Closed) return;
            _load = load;
            _trailer = trailer;
            _group = group;
            _since = Game.GameTime;
            _pending = true;
            _corrected = false;
        }

        private void Place()
        {
            var trailer = _trailer;
            if (trailer == null || !trailer.Exists()) { _pending = false; return; }
            bool loaded = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, trailer);
            float? center = loaded ? Deck(trailer, Vector3.Zero) : null;
            if (center == null && Game.GameTime - _since < 5000) return;
            _pending = false;
            var load = _load;
            var group = _group;
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, trailer.Model.Hash, min, max);
            float floor = min.GetResult<Vector3>().Z + Bed;
            for (int i = 0; i < 8; i++)
            {
                var spot = new Vector3(i % 2 == 0 ? -0.8f : 0.8f, 2.5f - i / 2 * 2f, floor);
                // Altura real de la plataforma en ese punto (un rayo hacia abajo sobre el remolque); si no se encuentra, la estimada.
                spot.Z = Deck(trailer, spot) ?? center ?? floor;
                if (load == Load.People) Rider(trailer, spot, group);
                else Crate(trailer, spot, Crates[i % Crates.Length]);
            }
            Diagnostics.StuckLog.Add(trailer.Position, $"carga del remolque: cubierta a {(center.HasValue ? center.Value.ToString("0.00") + " m (medida)" : "estimada")} sobre el origen");
        }

        // Un rayo desde arriba del remolque hasta debajo: lo primero que golpea del propio remolque es la cubierta.
        private static float? Deck(Vehicle trailer, Vector3 spot)
        {
            var from = trailer.GetOffsetPosition(new Vector3(spot.X, spot.Y, 4f));
            var to = trailer.GetOffsetPosition(new Vector3(spot.X, spot.Y, -2f));
            var hit = World.Raycast(from, to, IntersectFlags.Vehicles);
            if (!hit.DidHit || hit.HitEntity == null || hit.HitEntity.Handle != trailer.Handle) return null;
            return trailer.GetPositionOffset(hit.HitPosition).Z;
        }

        /// <summary>Se sientan en cuanto carga la animación.</summary>
        public void Update()
        {
            if (_pending) Place();
            Correct();
            if (_seated || _riders.Count == 0) return;
            Function.Call(Hash.REQUEST_ANIM_DICT, Sit);
            if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, Sit)) return;
            foreach (var ped in _riders)
                if (ped.Exists()) Function.Call(Hash.TASK_PLAY_ANIM, ped, Sit, "base", 8f, -8f, -1, 1, 0f, false, false, false);
            _seated = true;
            _seatedAt = Game.GameTime;
        }

        // Ya sentados, se mide dónde queda la pelvis respecto a la cubierta y se corrige una vez la diferencia.
        private void Correct()
        {
            if (!_seated || _corrected || Game.GameTime - _seatedAt < 1500 || _trailer == null || !_trailer.Exists()) return;
            _corrected = true;
            foreach (var ped in _riders)
            {
                if (!ped.Exists() || !_spots.TryGetValue(ped.Handle, out var local)) continue;
                var pelvis = Function.Call<Vector3>(Hash.GET_PED_BONE_COORDS, ped, 11816, 0f, 0f, 0f);
                float above = _trailer.GetPositionOffset(pelvis).Z - local.Z;
                float fix = SeatedPelvis - above;
                if (System.Math.Abs(fix) < 0.04f) continue;
                local.Z += fix;
                _spots[ped.Handle] = local;
                ped.AttachTo(_trailer, local, new Vector3(0f, 0f, local.X < 0f ? 90f : -90f));
                Diagnostics.StuckLog.Add(_trailer.Position, $"carga del remolque: persona corregida {fix:+0.00;-0.00} m (pelvis a {above:0.00} m de la cubierta)");
            }
        }

        // Con la pelvis sentada sobre la cubierta queda a unos 0,15 m.
        private const float SeatedPelvis = 0.15f;

        public void Delete()
        {
            foreach (var item in _items) if (item.Exists()) item.Delete();
            _items.Clear();
            _riders.Clear();
            _seated = false;
            _pending = false;
            _spots.Clear();
        }

        private void Rider(Vehicle trailer, Vector3 spot, RelationshipGroup group)
        {
            if (!Crew.Ready(ConvoySettings.Refugee) || !Pools.PedRoom) return;
            var ped = Crew.Person(ConvoySettings.Refugee, trailer.Position, group);
            if (ped == null) return;
            // Sin esto los bajarían al suelo al verlos en alto.
            GroundKeeper.Exempt(ped);
            var seat = spot + new Vector3(0f, 0f, 0.55f);
            _spots[ped.Handle] = seat;
            ped.AttachTo(trailer, seat, new Vector3(0f, 0f, spot.X < 0f ? 90f : -90f));
            _riders.Add(ped);
            _items.Add(ped);
        }

        private void Crate(Vehicle trailer, Vector3 spot, string name)
        {
            var model = new Model(name);
            if (!model.IsValid || !Crew.Ready(name)) return;
            var prop = World.CreateProp(model, trailer.Position, false, false);
            model.MarkAsNoLongerNeeded();
            if (prop == null) return;
            var low = new OutputArgument();
            var high = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, model.Hash, low, high);
            // El origen del objeto no está en su base: se sube lo que le falta para que apoye sobre la cubierta.
            prop.AttachTo(trailer, new Vector3(spot.X, spot.Y, spot.Z - low.GetResult<Vector3>().Z + 0.02f), Vector3.Zero);
            _items.Add(prop);
        }
    }
}
