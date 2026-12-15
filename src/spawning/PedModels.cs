using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Spawning
{
    /// <summary>Modelos de peatón que se mantienen en memoria para crear infectados sin esperas.</summary>
    internal sealed class PedModels
    {
        private static readonly string[] Names =
        {
            "a_m_m_business_01", "a_m_y_hipster_01", "a_f_y_tourist_01", "a_m_m_farmer_01", "a_f_m_downtown_01",
            "a_m_y_downtown_01", "a_m_y_skater_01", "a_f_y_business_02", "a_m_o_genstreet_01", "a_f_y_hipster_02",
            "a_m_y_beach_01", "a_f_m_beach_01", "s_m_m_paramedic_01", "s_m_y_cop_01", "s_m_y_construct_01",
            "a_m_m_tramp_01",
        };

        private readonly List<Model> _models = Names.Select(n => new Model(n)).Where(m => m.IsValid).ToList();

        public void Preload()
        {
            foreach (var model in _models) model.Request();
        }

        public Ped Create(Vector3 point)
        {
            var ready = _models.Where(m => m.IsLoaded).ToList();
            if (ready.Count == 0) return World.CreateRandomPed(point);
            return World.CreatePed(ready[Spawn.Next(0, ready.Count)], point);
        }

        public void Release()
        {
            foreach (var model in _models) model.MarkAsNoLongerNeeded();
        }
    }
}
