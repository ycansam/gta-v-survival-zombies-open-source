using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events.Rescue
{
    /// <summary>El cuerpo de quien pide ayuda: crearlo, dejarlo esperando y despedirlo sin que desaparezca a la vista.</summary>
    internal sealed class RescueSurvivor
    {
        private const float GoneAt = 120f;
        private static readonly string[] Models = { "a_m_y_hiker_01", "a_f_y_hiker_01", "a_m_m_farmer_01" };

        private readonly System.Func<RelationshipGroup> _group;
        private readonly List<Ped> _leaving = new List<Ped>();
        private Blip _blip;

        public RescueSurvivor(System.Func<RelationshipGroup> group) => _group = group;

        public Ped Ped { get; private set; }

        /// <summary>Lo crea junto al sitio; falso si la zona aún no está cargada o no cabe nadie más.</summary>
        public bool TryCreate(Vector3 near)
        {
            if (!Pools.PedRoom || !Spawn.Ground(near, out var ground)) return false;
            var safe = World.GetSafeCoordForPed(ground, false, 16);
            var at = safe != Vector3.Zero && safe.DistanceTo(ground) < 12f ? safe : ground;
            var model = new Model(Models[Spawn.Next(0, Models.Length)]);
            var ped = model.IsValid && model.Request(500) ? World.CreatePed(model, at) : World.CreateRandomPed(at);
            model.MarkAsNoLongerNeeded();
            if (ped == null || !ped.Exists()) return false;
            Pools.AddPed();
            Ped = ped;
            ped.IsPersistent = true;
            ped.RelationshipGroup = _group();
            ped.BlockPermanentEvents = true;
            Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
            _blip = ped.AddBlip();
            _blip.Color = BlipColor.Blue;
            _blip.Name = "Superviviente en apuros";
            return true;
        }

        /// <summary>Mientras espera al jugador no puede morir: al llegar tiene que seguir ahí.</summary>
        public void Waiting(bool waiting) => Ped.IsInvincible = waiting;

        /// <summary>Se va andando (o corriendo, si le han robado) y se borra cuando ya no se le ve.</summary>
        public void Release(Ped player, bool flee)
        {
            var ped = Ped;
            Detach();
            if (ped == null || !ped.Exists() || ped.IsDead) { if (ped != null && ped.Exists()) Leftovers.Keep(ped); return; }
            ped.IsInvincible = false;
            ped.Task.ClearAll();
            if (flee) Function.Call(Hash.TASK_SMART_FLEE_PED, ped, player, 200f, -1, false, false);
            else if (ped.IsInVehicle()) ped.Task.LeaveVehicle();
            else Function.Call(Hash.TASK_WANDER_IN_AREA, ped, ped.Position.X, ped.Position.Y, ped.Position.Z, 8f, 2f, 4f);
            _leaving.Add(ped);
        }

        public void TickLeaving(Ped player)
        {
            for (int i = _leaving.Count - 1; i >= 0; i--)
            {
                var ped = _leaving[i];
                if (ped.Exists() && (ped.IsOnScreen || ped.Position.DistanceTo(player.Position) < GoneAt)) continue;
                if (ped.Exists()) ped.Delete();
                _leaving.RemoveAt(i);
            }
        }

        public void Clear()
        {
            if (Ped != null && Ped.Exists()) Ped.Delete();
            Detach();
            foreach (var ped in _leaving) if (ped.Exists()) ped.Delete();
            _leaving.Clear();
        }

        /// <summary>Olvida el cuerpo y su punto sin borrarlo.</summary>
        public void Detach()
        {
            if (_blip != null && _blip.Exists()) _blip.Delete();
            _blip = null;
            Ped = null;
        }
    }
}
