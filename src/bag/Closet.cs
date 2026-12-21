using System.Collections.Generic;
using System.Linq;
using GTA;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Bag
{
    /// <summary>La ropa que se lleva en la mochila y la que se ha puesto encima del aspecto elegido.</summary>
    internal sealed class Closet
    {
        private readonly List<Garment> _stored = new List<Garment>();
        private readonly Dictionary<string, Garment> _worn = new Dictionary<string, Garment>();

        public IReadOnlyList<Garment> Stored => _stored;

        public string SaveLine => "ropa=" + string.Join(",", _stored.Select(g => g.Serialize()));

        public string WornLine => "puesto=" + string.Join(",", _worn.Values.Select(g => g.Serialize()));

        public void Load(IEnumerable<string> stored, IEnumerable<string> worn, Ped player)
        {
            _stored.Clear();
            _worn.Clear();
            _stored.AddRange(stored.Select(Garment.Parse).Where(g => g != null));
            foreach (var garment in worn.Select(Garment.Parse).Where(g => g != null && g.Fits(player))) Put(player, garment);
        }

        /// <summary>A veces aparece una prenda; devuelve su nombre.</summary>
        public string Find(Ped player, int percent)
        {
            if (Spawn.Next(0, 100) >= percent) return null;
            var garment = Garment.Random(player);
            if (garment == null) return null;
            _stored.Add(garment);
            return garment.Label;
        }

        /// <summary>Se pone la prenda y lo que llevaba vuelve a la mochila.</summary>
        public bool Wear(int index, Ped player)
        {
            var garment = _stored[index];
            if (!garment.Fits(player)) return false;
            var old = garment.Current(player);
            _stored.RemoveAt(index);
            if (old != null) _stored.Insert(index, old);
            Put(player, garment);
            return true;
        }

        public void Add(Garment garment) => _stored.Add(garment);

        /// <summary>
        /// Deja el hueco sin prenda y lo apunta como «puesto» (con la variante desnuda) para que al cargar la partida
        /// no vuelva la prenda del aspecto base.
        /// </summary>
        public void Unwear(Ped player, Garment bare) => Put(player, bare);

        public void Discard(int index) => _stored.RemoveAt(index);

        /// <summary>Al rehacer el personaje manda el aspecto nuevo.</summary>
        public void ForgetWorn() => _worn.Clear();

        private void Put(Ped player, Garment garment)
        {
            garment.Wear(player);
            _worn[$"{garment.Prop}{garment.Slot}"] = garment;
        }
    }
}
