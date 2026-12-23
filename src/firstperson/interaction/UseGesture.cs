using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.FirstPerson
{
    internal enum UseKind { Eat, Drink, Heal, Tool, PickUp }

    /// <summary>Gesto de manos, con su objeto, al usar algo del inventario. No bloquea el movimiento.</summary>
    internal sealed class UseGesture
    {
        private const int RightHandProp = 28422, LeftHandProp = 60309;
        // Solo torso y brazos, dejando el control al jugador.
        private const int Flags = 48, LoadMs = 2000;

        private struct Clip
        {
            public string Dict, Name, Prop;
            public int Ms, Bone;
        }

        private Clip _clip;
        private Prop _prop;
        private Ped _ped;
        private bool _pending, _playing;
        private int _until;

        public void Start(Ped player, UseKind kind)
        {
            Stop();
            if (player.IsInVehicle() || player.IsRagdoll) return;
            _ped = player;
            _clip = Of(kind);
            _pending = true;
            _until = Game.GameTime + LoadMs;
            Function.Call(Hash.REQUEST_ANIM_DICT, _clip.Dict);
        }

        public void Update()
        {
            if (_pending)
            {
                if (Game.GameTime >= _until) { Stop(); return; }
                if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, _clip.Dict)) return;
                if (_clip.Prop != null && !Attach()) return;
                Function.Call(Hash.TASK_PLAY_ANIM, _ped, _clip.Dict, _clip.Name, 4f, -4f, _clip.Ms, Flags, 0f, false, false, false);
                _pending = false;
                _playing = true;
                _until = Game.GameTime + _clip.Ms;
            }
            else if (_playing && (Game.GameTime >= _until || _ped.IsRagdoll || _ped.IsShooting)) Stop();
        }

        public void Stop()
        {
            if (_playing && _ped.Exists()) _ped.Task.ClearAnimation(_clip.Dict, _clip.Name);
            if (_pending || _playing) Function.Call(Hash.REMOVE_ANIM_DICT, _clip.Dict);
            _prop?.Delete();
            _prop = null;
            _pending = _playing = false;
        }

        private bool Attach()
        {
            var model = new Model(_clip.Prop);
            if (!model.IsInCdImage) return true;
            if (!model.Request(0)) return false;
            _prop = World.CreateProp(model, _ped.Position, false, false);
            model.MarkAsNoLongerNeeded();
            if (_prop != null)
                Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, _prop, _ped,
                    Function.Call<int>(Hash.GET_PED_BONE_INDEX, _ped, _clip.Bone),
                    0f, 0f, 0f, 0f, 0f, 0f, true, true, false, false, 2, true);
            return true;
        }

        private static Clip Of(UseKind kind)
        {
            switch (kind)
            {
                case UseKind.Eat:
                    return new Clip { Dict = "mp_player_inteat@burger", Name = "mp_player_int_eat_burger", Prop = "prop_cs_burger_01", Bone = LeftHandProp, Ms = 3000 };
                case UseKind.Drink:
                    return new Clip { Dict = "mp_player_intdrink", Name = "loop_bottle", Prop = "prop_ld_flow_bottle", Bone = LeftHandProp, Ms = 3000 };
                case UseKind.Heal:
                    return new Clip { Dict = "clothingshirt", Name = "try_shirt_positive_d", Bone = RightHandProp, Ms = 3000 };
                case UseKind.Tool:
                    return new Clip { Dict = "mp_arresting", Name = "a_uncuff", Bone = RightHandProp, Ms = 2500 };
                default:
                    return new Clip { Dict = "pickup_object", Name = "pickup_low", Bone = RightHandProp, Ms = 1000 };
            }
        }
    }
}
