using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Resources;
using UltimoRefugio.Saves;

namespace UltimoRefugio.Items
{
    /// <summary>
    /// Objetos tirados en el suelo. Los datos viven siempre y se guardan; el objeto físico solo existe
    /// cerca del jugador. Recoger uno lo borra del mundo y del guardado, así no se duplica.
    /// </summary>
    internal sealed class WorldItems
    {
        private const float ShowRadius = 70f, Reach = 1.6f;
        private static int MaxItems => UltimoRefugio.Config.CapsSettings.Get("suelo_objetos");

        private sealed class Lying
        {
            public ItemStack Stack;
            public string Id = PersistentId.New('i');
            public Vector3 Position;
            public Prop Prop;
            public bool Settled;
            /// <summary>Etiqueta de un objeto de botín de interior: no se guarda, no cuenta para el tope y queda fijo.</summary>
            public string Tag;
            public bool Fixed;
            public GroundLife Life = new GroundLife();
        }

        private readonly List<Lying> _items = new List<Lying>();
        private Lying _near;

        /// <summary>Se dispara al recoger un objeto etiquetado, con su etiqueta.</summary>
        public event System.Action<string> Taken;

        public int Count => _items.Count;
        public int Live => _items.Count(i => i.Prop != null);

        /// <summary>Para depuración: cuántos hay de cada rareza.</summary>
        public string RarityCounts => string.Join(" ", _items.GroupBy(i => i.Stack.Def.Rarity).OrderBy(g => g.Key)
            .Select(g => $"{RarityInfo.Name(g.Key)}:{g.Count()}"));

        public string SaveLine => "items=" + string.Join(",", _items.Where(i => i.Tag == null)
            .Select(i => PersistentId.Tag(GroundRules.Write(i.Stack, i.Position.X, i.Position.Y, i.Position.Z, i.Life.Left), i.Id)));

        public void Restore(IEnumerable<string> entries)
        {
            var known = new HashSet<string>(_items.Select(i => i.Id));
            foreach (var saved in entries)
            {
                string entry = saved;
                string id = PersistentId.Untag(ref entry, 'i');
                if (GroundRules.Read(entry, out var stack, out float x, out float y, out float z, out double left) && known.Add(id))
                    _items.Add(new Lying { Id = id, Stack = stack, Position = new Vector3(x, y, z), Life = new GroundLife(left) });
            }
        }

        /// <summary>Deja el objeto en el suelo.</summary>
        /// <param name="temporary">Lo suelta el jugador o un suceso: caduca. El botín del mundo se queda.</param>
        public void Drop(ItemStack stack, Vector3 position, bool temporary = false)
        {
            if (stack == null || stack.Count <= 0) return;
            if (_items.Count(i => i.Tag == null) >= MaxItems && GroundCap.Victim(_items,
                    i => i.Tag == null && ExpiryRules.Expires(i.Stack.Def), i => i.Life.Temporary) is Lying victim)
            {
                UltimoRefugio.Diagnostics.StuckLog.Trace($"suelo: tope de {MaxItems}, se olvida {victim.Stack.Def.Id}");
                Forget(victim);
            }
            _items.Add(new Lying { Stack = stack, Position = position, Life = temporary ? new GroundLife() : GroundLife.Forever() });
        }

        /// <summary>Objeto de botín etiquetado (interiores): no se guarda ni cuenta para el tope; fijo, queda donde se pone.</summary>
        public void DropTagged(ItemStack stack, Vector3 position, string tag, bool isFixed)
        {
            if (stack == null || stack.Count <= 0 || tag == null) return;
            _items.Add(new Lying { Stack = stack, Position = position, Tag = tag, Fixed = isFixed });
        }

        /// <summary>Quita del mundo los objetos cuya etiqueta empieza por el prefijo.</summary>
        public void RemoveTagged(string prefix)
        {
            foreach (var item in _items.Where(i => i.Tag != null && i.Tag.StartsWith(prefix)).ToList()) Forget(item);
        }

        /// <param name="played">Segundos de juego real desde la llamada anterior.</param>
        public void Update(Ped player, double played)
        {
            _near = null;
            float best = Reach;
            foreach (var item in _items.ToList())
            {
                // El botín de interior (etiquetado) lo pone y lo quita el propio interior.
                if (item.Tag == null && ExpiryRules.Expires(item.Stack.Def)
                    && item.Life.Elapse(played, item.Prop != null && item.Prop.Exists() && item.Prop.IsOnScreen))
                {
                    Forget(item);
                    continue;
                }
                float distance = item.Position.DistanceTo(player.Position);
                if (distance < ShowRadius && (item.Prop == null || !item.Prop.Exists())) Create(item);
                else if (distance >= ShowRadius + 15f && item.Prop != null) Hide(item);
                else if (item.Prop != null && !item.Fixed) Follow(item);
                if (distance < best) { best = distance; _near = item; }
            }
        }

        public Vector3 PromptAt => _near == null ? Vector3.Zero : _near.Position + new Vector3(0f, 0f, 0.5f);

        public string Prompt => _near == null ? null
            : $"Pulsa ~INPUT_CONTEXT~ para coger {Label(_near.Stack)}";

        /// <summary>Si hay algo tirado a menos de esa distancia en planta.</summary>
        public bool AnyNear(GTA.Math.Vector3 at, float radius) => _items.Any(i => i.Position.DistanceTo2D(at) < radius);

        /// <param name="special">Objetos que no van a la rejilla (prendas): devuelve verdadero si los ha recogido.</param>
        public bool PickUp(Inventory inventory, System.Func<ItemStack, bool> special)
        {
            if (_near == null) return false;
            var item = _near;
            bool wasSpecial = false;
            if (!GroundRules.Take(item.Stack, s => wasSpecial = special(s), inventory.Slots))
            {
                UltimoRefugio.Ui.Notices.Fail("No te cabe: tira algo o usa una mochila mayor.");
                return true;
            }
            if (!wasSpecial) UltimoRefugio.Ui.Notices.Info($"Recoges {Label(item.Stack)}.");
            Forget(item);
            RaiseTaken(item);
            return true;
        }

        public void Clear()
        {
            foreach (var item in _items) Hide(item);
        }

        public static string Label(ItemStack stack) =>
            (stack.Def.Id == "garment" ? UltimoRefugio.Bag.Clothing.GarmentNames.OfStack(stack.Attachments) : stack.Count > 1 ? $"{stack.Def.Name} x{stack.Count}" : stack.Def.Name) + $" [{RarityInfo.Name(stack.Def.Rarity)}]";

        private void RaiseTaken(Lying item)
        {
            if (item.Tag != null) Taken?.Invoke(item.Tag);
        }

        private void Forget(Lying item)
        {
            Hide(item);
            _items.Remove(item);
            if (_near == item) _near = null;
        }

        private static void Create(Lying item)
        {
            var def = item.Stack.Def;
            if (def.IsWeapon)
            {
                int hash = Function.Call<int>(Hash.GET_WEAPONTYPE_MODEL, def.Weapon);
                if (TryCreate(item, new Model(hash), def.Id)) return;
            }
            foreach (var name in ItemModels.For(def))
                if (TryCreate(item, new Model(name), name)) return;
        }

        private static bool TryCreate(Lying item, Model model, string name)
        {
            if (!model.IsValid || !model.Request(300)) return false;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("crear objeto de suelo " + name + " en " + item.Position);
            var prop = World.CreateProp(model, item.Fixed ? item.Position : item.Position + new Vector3(0f, 0f, 0.15f), false, true);
            model.MarkAsNoLongerNeeded();
            if (prop == null) return false;
            if (!item.Fixed) Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, prop);
            // Congelado solo hasta que cargue el suelo (no se hunde); luego pasa a ser dinámico (ver Follow).
            prop.IsPositionFrozen = true;
            item.Settled = item.Fixed;
            item.Prop = prop;
            return true;
        }

        /// <summary>Con el suelo cargado el objeto se suelta con física y colisión; si se mueve, el dato lo sigue.</summary>
        private static void Follow(Lying item)
        {
            var prop = item.Prop;
            if (!prop.Exists()) return;
            if (!item.Settled)
            {
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, item.Position.X, item.Position.Y, item.Position.Z);
                if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, prop)) return;
                Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, prop);
                Function.Call(Hash.SET_ENTITY_COLLISION, prop, true, true);
                Function.Call(Hash.SET_ENTITY_DYNAMIC, prop, true);
                prop.IsPositionFrozen = false;
                Function.Call(Hash.ACTIVATE_PHYSICS, prop);
                item.Settled = true;
                item.Position = prop.Position;
                return;
            }
            if (prop.Position.DistanceTo(item.Position) > 0.05f) item.Position = prop.Position;
        }

        private static void Hide(Lying item)
        {
            if (item.Prop != null && item.Prop.Exists()) item.Prop.Delete();
            item.Prop = null;
        }
    }
}
