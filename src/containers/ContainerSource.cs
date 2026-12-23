using GTA;
using GTA.Math;
using UltimoRefugio.Vehicles;

namespace UltimoRefugio.Containers
{
    /// <summary>Un mueble como origen del menú de contenedor.</summary>
    internal sealed class ContainerSource : IStorageSource
    {
        private readonly Vector3 _at;

        public ContainerSource(string title, Vector3 at)
        {
            Title = title;
            _at = at;
        }

        public string Title { get; }
        public string SideTitle => Title;
        public bool Valid(Ped player) => _at.DistanceTo(player.Position) < 4f;
        public void Opened() { }
        public void Closed() { }
    }
}
