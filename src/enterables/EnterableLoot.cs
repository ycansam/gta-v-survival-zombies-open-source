using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Interiors;
using UltimoRefugio.Items;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Enterables
{
    /// <summary>
    /// El botín e infectados de un sitio, creados poco a poco (uno por llamada) tras entrar: nada de golpe.
    /// La rareza del lugar sube la parte de objetos raros del sorteo (LootRoller).
    /// </summary>
    internal sealed class EnterableLoot
    {
        private readonly WorldItems _items;
        private readonly InteriorPopulation _population;
        private readonly LootRoller _roller = new LootRoller(() => Spawn.Range(0f, 1f));
        private readonly Queue<Action> _work = new Queue<Action>();

        public EnterableLoot(WorldItems items, InteriorPopulation population)
        {
            _items = items;
            _population = population;
        }

        public int Pending => _work.Count;

        /// <summary>
        /// Apunta el trabajo de un sitio; falso si el juego no admite más objetos (se reintenta otra vez).
        /// Con <paramref name="items"/> falso (botín de interiores activo) solo se encolan los infectados.
        /// </summary>
        public bool Stock(EnterableSite site, Vector3 inside, bool items = true)
        {
            if (items && !PropBudget.HasRoom) return false;
            // En el campo la rareza baja: los mejores sitios están en la ciudad.
            float quality = site.Quality * (new Vector3(0f, -1000f, 0f).DistanceTo2D(site.Door) < 2500f ? 1f : 0.85f);
            int count = 4 + (int)Math.Round(quality * 5f) + Spawn.Next(0, 3);
            for (int i = 0; i < (items ? count : 0); i++)
            {
                int index = i;
                _work.Enqueue(() => DropOne(site.Place, quality, inside, index));
            }
            int infected = Config.DensitySettings.Increased(site.Infected, Spawn.Range(0f, 1f));
            for (int i = 0; i < infected; i++) _work.Enqueue(() => _population.PlaceOne(inside));
            return true;
        }

        /// <summary>Hace una parte del trabajo (los infectados cuentan igual que un objeto).</summary>
        public void Pump(int steps)
        {
            for (int i = 0; i < steps && _work.Count > 0; i++) _work.Dequeue()();
        }

        public void Cancel() => _work.Clear();

        private void DropOne(LootPlace place, float quality, Vector3 inside, int index)
        {
            // Ningún sitio se queda sin botín: si el sorteo no da nada se reintenta y, al final, se usa el perfil genérico.
            ItemStack stack = null;
            for (int attempt = 0; attempt < 3 && stack == null; attempt++) stack = _roller.Roll(place, quality);
            if (stack == null) stack = _roller.Roll(LootPlace.Other, quality);
            if (stack == null) return;
            double angle = index * 2.4;
            var near = inside + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * (1.5f + 0.5f * index);
            var point = World.GetSafeCoordForPed(near, false, 16);
            if (point == Vector3.Zero || Math.Abs(point.Z - inside.Z) > 2f || Indoors.At(point) != Indoors.At(inside)) point = inside;
            _items.Drop(stack, point + new Vector3(0f, 0f, 0.1f));
        }
    }
}
