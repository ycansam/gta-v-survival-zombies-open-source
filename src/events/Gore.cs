using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events
{
    /// <summary>Lo que rodea a un nido: cadáveres, sangre, moscas, humo y un resplandor rojo.</summary>
    internal sealed class Gore
    {
        private const int Bodies = 4, Stains = 14;
        private const float Close = 110f;
        private static readonly int[] BloodDecals = { 1010, 1015, 1017 };
        private static readonly string[] Wounds = { "BigHitByVehicle", "SCR_Torture", "Explosion_Large", "Fall" };

        private readonly Vector3 _center;
        private readonly List<Ped> _bodies = new List<Ped>();
        private readonly List<int> _decals = new List<int>(), _effects = new List<int>();
        private bool _dressed;

        public Gore(Vector3 center) => _center = center;

        /// <summary>Se llama en cada fotograma: la luz dura uno solo.</summary>
        public void Draw(Ped player)
        {
            float distance = player.Position.DistanceTo(_center);
            if (distance > Close * 2f) return;
            float pulse = 2.5f + (float)Math.Sin(Game.GameTime / 420.0) * 1.5f;
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, _center.X, _center.Y, _center.Z + 1.5f, 255, 20, 10, 14f, pulse);
            // Manchas y partículas solo prenden con el terreno cargado.
            if (!_dressed && distance < Close) Dress();
        }

        public void Remove()
        {
            foreach (var body in _bodies.Where(b => b.Exists())) body.Delete();
            foreach (int decal in _decals) Function.Call(Hash.REMOVE_DECAL, decal);
            foreach (int effect in _effects) Function.Call(Hash.STOP_PARTICLE_FX_LOOPED, effect, false);
            _bodies.Clear();
            _decals.Clear();
            _effects.Clear();
            _dressed = false;
        }

        private void Dress()
        {
            Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core");
            if (!Function.Call<bool>(Hash.HAS_NAMED_PTFX_ASSET_LOADED, "core")) return;
            _dressed = true;
            for (int i = 0; i < Stains; i++)
                if (Spawn.Ground(Spawn.Around(_center, 0.2f, 9f), out var at)) Stain(at, Spawn.Range(1.2f, 3.5f));
            for (int i = 0; i < Bodies && Pools.PedRoom; i++)
            {
                if (!Spawn.Ground(Spawn.Around(_center, 2.5f, 7f), out var at)) continue;
                var body = World.CreateRandomPed(at);
                if (body == null) continue;
                Pools.AddPed();
                body.IsPersistent = true;
                Function.Call(Hash.APPLY_PED_DAMAGE_PACK, body, Wounds[i % Wounds.Length], 0f, 1f);
                body.Kill();
                _bodies.Add(body);
                Stain(at, 2.5f);
                Effect("ent_amb_fly_swarm", at + new Vector3(0f, 0f, 0.4f), 1f);
            }
            Effect("ent_amb_fly_swarm", _center + new Vector3(0f, 0f, 1f), 2f);
            Effect("ent_amb_smoke_foundry", _center, 0.6f);
        }

        private void Stain(Vector3 at, float size)
        {
            int decal = Function.Call<int>(Hash.ADD_DECAL, BloodDecals[Spawn.Next(0, BloodDecals.Length)],
                at.X, at.Y, at.Z + 0.5f, 0f, 0f, -1f, 0f, 1f, 0f, size, size, 0.2f, 0f, 0f, 1f, -1f, false, false, false);
            if (decal != 0) _decals.Add(decal);
        }

        private void Effect(string name, Vector3 at, float scale)
        {
            Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
            int effect = Function.Call<int>(Hash.START_PARTICLE_FX_LOOPED_AT_COORD, name, at.X, at.Y, at.Z,
                0f, 0f, 0f, scale, false, false, false, false);
            if (effect != 0) _effects.Add(effect);
        }
    }
}
