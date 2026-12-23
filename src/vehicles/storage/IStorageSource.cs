using GTA;

namespace UltimoRefugio.Vehicles
{
    /// <summary>De dónde sale lo que se ve a la izquierda del menú de contenedor.</summary>
    internal interface IStorageSource
    {
        string Title { get; }
        string SideTitle { get; }
        /// <summary>Falso si ya no se puede seguir abierto (lejos, desaparecido).</summary>
        bool Valid(Ped player);
        void Opened();
        void Closed();
    }
}
