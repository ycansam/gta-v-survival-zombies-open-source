using System.Collections.Generic;
using System.Linq;
using GTA;
using UltimoRefugio.Bag.Clothing;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Bag
{
    /// <summary>La ropa que se lleva en la mochila y la que se ha puesto encima del aspecto elegido.</summary>
    internal sealed class Closet
    {
        private readonly List<Garment> _stored = new List<Garment>();
        private readonly Dictionary<string, Garment> _worn = new Dictionary<string, Garment>();

        public IReadOnlyList<Garment> Stored => _stored;
        public bool Full => _stored.Count >= ClothingSettings.ClosetLimit;

        public string SaveLine => "ropa=" + string.Join(",", _stored.Select(g => g.Serialize()));

        public string WornLine => "puesto=" + string.Join(",", _worn.Values.Select(g => g.Serialize()));

        public void Load(IEnumerable<string> stored, IEnumerable<string> worn, Ped player)
        {
            _stored.Clear();
            _worn.Clear();
            _stored.AddRange(stored.Select(Garment.Parse).Where(g => g != null && (g.Prop || g.Slot != 5)));
            // El hueco 5 es de la mochila equipada: la ropa de partidas viejas que lo usaba no se vuelve a poner.
            foreach (var garment in worn.Select(Garment.Parse).Where(g => g != null && g.Fits(player) && (g.Prop || g.Slot != 5))) Put(player, garment);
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

        // Lo tirado desde la mochila: al recogerlo vuelve como estaba.
        private readonly HashSet<string> _thrown = new HashSet<string>();

        public void Add(Garment garment)
        {
            // Alguna prenda encontrada viene manchada de sangre.
            if (!_thrown.Remove(garment.Serialize()) && Spawn.Next(0, 100) < 12)
                GarmentStains.Stain(GarmentStains.Key(garment.Model, garment.Prop, garment.Slot, garment.Drawable, garment.Texture));
            _stored.Add(garment);
        }

        /// <summary>
        /// Deja el hueco sin prenda y lo apunta como «puesto» (con la variante desnuda) para que al cargar la partida
        /// no vuelva la prenda del aspecto base.
        /// </summary>
        public void Unwear(Ped player, Garment bare) => Put(player, bare);

        /// <summary>Saca la prenda de la mochila para tirarla.</summary>
        public Garment Discard(int index)
        {
            var garment = _stored[index];
            _stored.RemoveAt(index);
            _thrown.Add(garment.Serialize());
            return garment;
        }

        /// <summary>Al rehacer el personaje manda el aspecto nuevo.</summary>
        public void ForgetWorn() => _worn.Clear();

        private void Put(Ped player, Garment garment)
        {
            garment.Wear(player);
            _worn[$"{garment.Prop}{garment.Slot}"] = garment;
        }
    }
}
