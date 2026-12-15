using GTA;
using GTA.Native;
using UltimoRefugio.Saves;

namespace UltimoRefugio.Character
{
    /// <summary>Viste al jugador con su aspecto o le devuelve el de la historia.</summary>
    internal sealed class Wardrobe
    {
        // Un personaje propio no puede morir de verdad (colgaría el juego): se le da un colchón de
        // salud y el mod lo da por caído al llegar al suelo del colchón.
        private const int CustomHealth = 1000, CustomFloor = 900;
        // (chaqueta, camiseta, brazos)
        private static readonly int[][] Male = { new[] { 0, 15, 0 }, new[] { 1, 15, 0 }, new[] { 5, 15, 5 }, new[] { 9, 15, 0 }, new[] { 16, 15, 0 } };
        private static readonly int[][] Female = { new[] { 0, 14, 0 }, new[] { 2, 14, 2 }, new[] { 3, 14, 3 }, new[] { 5, 14, 4 }, new[] { 9, 14, 9 } };

        private static int _original = Game.GenerateHash("player_zero");

        public static bool IsCustom
        {
            get
            {
                int model = Game.Player.Character.Model.Hash;
                return model == Game.GenerateHash("mp_m_freemode_01") || model == Game.GenerateHash("mp_f_freemode_01");
            }
        }

        /// <summary>Salud a partir de la cual el jugador se da por muerto.</summary>
        public static int Floor => IsCustom ? CustomFloor : 100;

        public void Wear(Look look)
        {
            if (!look.Custom)
            {
                Undress();
                return;
            }
            Become(Game.GenerateHash(look.Female ? "mp_f_freemode_01" : "mp_m_freemode_01"));
            var ped = Game.Player.Character;
            // El modelo nuevo nace como civil: vuelve al bando del jugador.
            Function.Call(Hash.SET_PED_RELATIONSHIP_GROUP_HASH, ped, Game.GenerateHash("PLAYER"));
            ped.MaxHealth = CustomHealth;
            if (ped.Health < CustomFloor) ped.Health = CustomHealth;
            Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, ped);
            float mix = look[3] / 10f;
            Function.Call(Hash.SET_PED_HEAD_BLEND_DATA, ped, look[1], look[2] + 21, 0, look[1], look[2] + 21, 0, mix, mix, 0f, false);
            var outfit = (look.Female ? Female : Male)[look[6]];
            Set(ped, 2, look[4]);
            Function.Call(Hash.SET_PED_HAIR_TINT, ped, look[5], look[5]);
            Set(ped, 11, outfit[0]);
            Set(ped, 8, outfit[1]);
            Set(ped, 3, outfit[2]);
            Set(ped, 4, look[7]);
            Set(ped, 6, look[8]);
        }

        public void Undress()
        {
            if (IsCustom) Become(_original);
        }

        private static void Set(Ped ped, int component, int drawable) =>
            Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, component, drawable, 0, 0);

        // Cambiar de modelo vacía los bolsillos: se conservan las armas.
        private static void Become(int hash)
        {
            if (Game.Player.Character.Model.Hash == hash) return;
            var model = new Model(hash);
            if (!model.Request(3000)) return;
            if (!IsCustom) _original = Game.Player.Character.Model.Hash;
            var weapons = PlayerSnapshot.Weapons(Game.Player.Character);
            Game.Player.ChangeModel(model);
            model.MarkAsNoLongerNeeded();
            PlayerSnapshot.GiveWeapons(Game.Player.Character, weapons);
        }
    }
}
