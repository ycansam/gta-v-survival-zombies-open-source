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

        public void Fill(Load load, Vehicle trailer, RelationshipGroup group)
        {
            if (load == Load.Closed) return;
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, trailer.Model.Hash, min, max);
            float floor = min.GetResult<Vector3>().Z + Bed;
            for (int i = 0; i < 8; i++)
            {
                var spot = new Vector3(i % 2 == 0 ? -0.8f : 0.8f, 2.5f - i / 2 * 2f, floor);
                if (load == Load.People) Rider(trailer, spot, group);
                else Crate(trailer, spot, Crates[i % Crates.Length]);
            }
        }

        /// <summary>Se sientan en cuanto carga la animación.</summary>
        public void Update()
        {
            if (_seated || _riders.Count == 0) return;
            Function.Call(Hash.REQUEST_ANIM_DICT, Sit);
            if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, Sit)) return;
            foreach (var ped in _riders)
                if (ped.Exists()) Function.Call(Hash.TASK_PLAY_ANIM, ped, Sit, "base", 8f, -8f, -1, 1, 0f, false, false, false);
            _seated = true;
        }

        public void Delete()
        {
            foreach (var item in _items) if (item.Exists()) item.Delete();
            _items.Clear();
            _riders.Clear();
            _seated = false;
        }

        private void Rider(Vehicle trailer, Vector3 spot, RelationshipGroup group)
        {
            if (!Crew.Ready(ConvoySettings.Refugee) || !Pools.PedRoom) return;
            var ped = Crew.Person(ConvoySettings.Refugee, trailer.Position, group);
            if (ped == null) return;
            // Sin esto los bajarían al suelo al verlos en alto.
            GroundKeeper.Exempt(ped);
            ped.AttachTo(trailer, spot + new Vector3(0f, 0f, 0.55f), new Vector3(0f, 0f, spot.X < 0f ? 90f : -90f));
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
            prop.AttachTo(trailer, spot, Vector3.Zero);
            _items.Add(prop);
        }
    }
}
