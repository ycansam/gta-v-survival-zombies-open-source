using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Enterables
{
    /// <summary>
    /// Pide el IPL de un interior al acercarse y lo quita al alejarse, uno por llamada: nunca a la vez ni al arrancar.
    /// </summary>
    internal sealed class IplLoader
    {
        private readonly HashSet<string> _loaded = new HashSet<string>();

        // Los del interior en el que se está: no se quitan hasta soltarlos.
        private readonly HashSet<string> _held = new HashSet<string>();

        public int Loaded => _loaded.Count;

        public void Update(Vector3 player, EnterableCatalog catalog, string keepSite)
        {
            var wanted = new HashSet<string>();
            string pending = null;
            foreach (var site in catalog.All)
            {
                if (site.Interior == null) continue;
                bool near = site.Door.DistanceTo2D(player) < EnterableSettings.IplNear || site.Id == keepSite;
                foreach (string ipl in site.Interior.Ipls)
                {
                    if (near) { wanted.Add(ipl); if (pending == null && !_loaded.Contains(ipl)) pending = ipl; }
                }
            }
            if (pending != null)
            {
                Function.Call(Hash.REQUEST_IPL, pending);
                _loaded.Add(pending);
                return;
            }
            foreach (string ipl in _loaded.Where(i => !wanted.Contains(i) && !_held.Contains(i)).ToList())
            {
                if (Far(ipl, player, catalog)) { Function.Call(Hash.REMOVE_IPL, ipl); _loaded.Remove(ipl); return; }
            }
        }

        /// <summary>Pide ya los IPL de un interior (al entrar, con la pantalla en negro).</summary>
        public void Require(InteriorDef def)
        {
            foreach (string ipl in def.Ipls)
            {
                Function.Call(Hash.REQUEST_IPL, ipl);
                _loaded.Add(ipl);
                _held.Add(ipl);
            }
        }

        public void Release() => _held.Clear();

        public void Clear()
        {
            foreach (string ipl in _loaded) Function.Call(Hash.REMOVE_IPL, ipl);
            _loaded.Clear();
            _held.Clear();
        }

        private static bool Far(string ipl, Vector3 player, EnterableCatalog catalog) =>
            catalog.All.Where(s => s.Interior != null && s.Interior.Ipls.Contains(ipl))
                .All(s => s.Door.DistanceTo2D(player) > EnterableSettings.IplFar);
    }
}
