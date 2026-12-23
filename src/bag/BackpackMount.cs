using GTA;
using GTA.Native;
using UltimoRefugio.Character;

namespace UltimoRefugio.Bag
{
    /// <summary>
    /// La mochila a la vista: prenda del hueco 5 en el personaje propio y objeto enganchado en los de la historia.
    /// </summary>
    internal sealed class BackpackMount
    {
        private static readonly string[] Models = { "prop_michael_backpack", "p_ld_heist_bag_01", "prop_cs_shopping_bag" };
        private const int RetryMs = 1000, BagSlot = 5;

        private readonly BackpackPlacements _placements;
        private Prop _prop;
        private string _model;
        private int _ped;
        private int _version;
        private int _retryAt;
        private int _cloth = -1; // drawable puesto por la mochila; -1 si no ha puesto ninguno

        public BackpackMount(BackpackPlacements placements) => _placements = placements;

        /// <summary>Cada fotograma con mochila puesta: repone lo perdido y la oculta dentro del coche.</summary>
        public void Keep(Ped player, string bag)
        {
            _placements.Poll(Game.GameTime);
            // En moto o quad se ve; dentro de una cabina atravesaría el asiento.
            var car = player.CurrentVehicle;
            bool visible = car == null || car.Model.IsBike || car.Model.IsQuadBike || car.Model.IsBicycle;
            if (Dress(player, bag, visible)) return;
            Undress(player);
            bool exists = _prop != null && _prop.Exists();
            // Cambiar de cuerpo o reaparecer deja el prop en el personaje anterior.
            if (!exists || _ped != player.Handle || !Function.Call<bool>(Hash.IS_ENTITY_ATTACHED_TO_ENTITY, _prop, player))
            {
                if (Game.GameTime >= _retryAt) Create(player);
                return;
            }
            if (_version != _placements.Version) Attach(player);
            if (_prop.IsVisible != visible) _prop.IsVisible = visible;
        }

        public void Show(Ped player, string bag)
        {
            Hide();
            _retryAt = 0;
            Keep(player, bag);
        }

        public void Hide()
        {
            DeleteProp();
            Undress(Game.Player.Character);
        }

        /// <summary>Pone la prenda; falso si este cuerpo o esta mochila van con objeto.</summary>
        private bool Dress(Ped player, string bag, bool visible)
        {
            if (!Wardrobe.IsCustom) return false;
            var look = _placements.Clothing(bag, !Function.Call<bool>(Hash.IS_PED_MALE, player));
            if (look.Drawable < 0 || look.Drawable >= Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, player, BagSlot))
                return false;
            DeleteProp();
            // Saltando en paracaídas el hueco es del juego.
            if (Function.Call<int>(Hash.GET_PED_PARACHUTE_STATE, player) >= 0) return true;
            if (!visible)
            {
                Undress(player);
                return true;
            }
            if (Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, player, BagSlot) != look.Drawable
                || Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, player, BagSlot) != look.Texture)
                Function.Call(Hash.SET_PED_COMPONENT_VARIATION, player, BagSlot, look.Drawable, look.Texture, 0);
            _cloth = look.Drawable;
            return true;
        }

        private void Undress(Ped player)
        {
            if (_cloth < 0) return;
            if (Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, player, BagSlot) == _cloth)
                Function.Call(Hash.SET_PED_COMPONENT_VARIATION, player, BagSlot, 0, 0, 0);
            _cloth = -1;
        }

        private void Create(Ped player)
        {
            DeleteProp();
            _retryAt = Game.GameTime + RetryMs;
            foreach (var name in Models)
            {
                var model = new Model(name);
                if (!model.IsValid || !model.Request(300)) continue;
                var prop = World.CreateProp(model, player.Position, false, false);
                model.MarkAsNoLongerNeeded();
                if (prop == null) continue;
                prop.IsCollisionEnabled = false;
                _prop = prop;
                _model = name;
                Attach(player);
                return;
            }
        }

        private void DeleteProp()
        {
            if (_prop != null && _prop.Exists()) _prop.Delete();
            _prop = null;
        }

        private void Attach(Ped player)
        {
            var female = !Function.Call<bool>(Hash.IS_PED_MALE, player);
            var p = _placements.Get(_model, female);
            int bone = Function.Call<int>(Hash.GET_PED_BONE_INDEX, player, p.Bone);
            if (bone < 0) bone = Function.Call<int>(Hash.GET_PED_BONE_INDEX, player, 24818);
            Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, _prop, player, bone, p.Offset.X, p.Offset.Y, p.Offset.Z,
                p.Rotation.X, p.Rotation.Y, p.Rotation.Z, true, false, false, true, 1, true);
            _ped = player.Handle;
            _version = _placements.Version;
        }
    }
}
