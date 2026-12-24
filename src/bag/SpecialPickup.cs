using GTA;
using GTA.UI;
using UltimoRefugio.Bag.Clothing;
using UltimoRefugio.Items;
using UltimoRefugio.Weapons;

namespace UltimoRefugio.Bag
{
    /// <summary>Lo que no va a la rejilla al cogerlo: las armas se equipan y la ropa va al ropero.</summary>
    internal sealed class SpecialPickup
    {
        private readonly Closet _closet;
        private readonly OneWeapon _oneWeapon;

        public SpecialPickup(Closet closet, OneWeapon oneWeapon)
        {
            _closet = closet;
            _oneWeapon = oneWeapon;
        }

        /// <summary>Verdadero si ya se ha quedado con el objeto.</summary>
        public bool Take(ItemStack stack)
        {
            if (stack.Def.IsWeapon) return TakeWeapon(stack);
            return stack.Def.Category == ItemCategory.Clothing && TakeClothing(stack);
        }

        /// <summary>«Coger todo» no cambia un arma que ya se lleva en la mano por otra.</summary>
        public bool CanTakeAll(ItemStack stack) => !stack.Def.IsWeapon || _oneWeapon.IsFree(stack.Def.Weapon);

        private bool TakeWeapon(ItemStack stack)
        {
            _oneWeapon.Equip(Game.Player.Character, WeaponData.FromStack(stack));
            UltimoRefugio.Ui.Notices.Good($"Coges {stack.Def.Name}.");
            return true;
        }

        private bool TakeClothing(ItemStack stack)
        {
            if (_closet.Full) { UltimoRefugio.Ui.Notices.Fail("El ropero está lleno: tira alguna prenda."); return false; }
            var garment = stack.Def.Id == "garment" ? Garment.Parse((stack.Attachments ?? "").Replace('_', ':')) : null;
            if (garment == null) garment = GarmentPicker.Pick(stack.Def.Id, Game.Player.Character);
            if (garment == null)
            {
                UltimoRefugio.Ui.Notices.Fail("No hay nada de tu talla.");
                return false;
            }
            _closet.Add(garment);
            UltimoRefugio.Ui.Notices.Good($"Recoges {garment.Label}.");
            return true;
        }
    }
}
