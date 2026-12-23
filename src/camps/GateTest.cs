using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Camps
{
    /// <summary>Saca delante del jugador los autobuses de la entrada, uno tras otro, para ver cuál se cruza.</summary>
    internal sealed class GateTest
    {
        private Prop _shown;
        private int _next;

        public void Next(Ped player)
        {
            Clear();
            string name = CampMaterials.GateBuses[_next++ % CampMaterials.GateBuses.Length];
            var at = player.Position + player.ForwardVector * 9f;
            _shown = Spawn.Standing(name, Spawn.Ground(at, out var ground) ? ground : at, player.Heading);
            if (_shown == null)
            {
                UltimoRefugio.Ui.Notices.Status(name + ": no se puede crear aquí", 5000);
                return;
            }
            PropKeeper.Watch(_shown, name);
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, _shown.Model.Hash, min, max);
            var size = max.GetResult<Vector3>() - min.GetResult<Vector3>();
            UltimoRefugio.Ui.Notices.Status($"{name}  {size.X:0.0} x {size.Y:0.0} x {size.Z:0.0} m  (autobús {(_next - 1) % CampMaterials.GateBuses.Length + 1})", 8000);
        }

        public void Clear()
        {
            if (_shown != null && _shown.Exists()) _shown.Delete();
            _shown = null;
        }
    }
}
