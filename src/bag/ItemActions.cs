using System;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Bag
{
    /// <summary>Qué pasa al usar o tirar lo que hay en un hueco.</summary>
    internal sealed class ItemActions
    {
        private const int Healing = 50;

        private readonly Inventory _inventory;
        private readonly Needs _needs;
        private readonly Closet _closet;
        private readonly UltimoRefugio.Weapons.WorldWeapons _world;
        private readonly UltimoRefugio.Items.WorldItems _items;
        private readonly BackpackGear _gear;
        private readonly UltimoRefugio.Weapons.OneWeapon _weapons;

        public ItemActions(Inventory inventory, Needs needs, Closet closet, UltimoRefugio.Weapons.WorldWeapons world, UltimoRefugio.Items.WorldItems items, BackpackGear gear,
            UltimoRefugio.Weapons.OneWeapon weapons)
        {
            _gear = gear;
            _weapons = weapons;
            _world = world;
            _items = items;
            _inventory = inventory;
            _needs = needs;
            _closet = closet;
        }

        public void Use(BagItem item, Ped player)
        {
            switch (item.Kind)
            {
                case BagKind.Weapon:
                    Function.Call(Hash.SET_CURRENT_PED_WEAPON, player, unchecked((uint)item.Key), true);
                    break;
                case BagKind.Stack:
                    UseStack(item.Key, player);
                    break;
                case BagKind.Accessory:
                    Detach(unchecked((uint)item.Key), player);
                    break;
                case BagKind.Pack:
                    if (!_gear.Remove(player)) Notification.Show("Vacía antes la mochila: no cabría lo que llevas.");
                    break;
                case BagKind.Clothing:
                    if (!_closet.Wear(item.Key, player)) Notification.Show("Eso no te vale con este cuerpo.");
                    break;
                default:
                    Notification.Show("Ahora no hace falta.");
                    break;
            }
        }

        /// <summary>Tira una unidad.</summary>
        public void Drop(BagItem item, Ped player)
        {
            switch (item.Kind)
            {
                case BagKind.Weapon:
                    uint gun = unchecked((uint)item.Key);
                    _world.Drop(UltimoRefugio.Weapons.WeaponData.Capture(player, gun), player);
                    Function.Call(Hash.REMOVE_WEAPON_FROM_PED, player, gun);
                    break;
                case BagKind.Stack:
                    var thrown = _inventory.Slots.Take(item.Key, 1);
                    _items.Drop(thrown, player.Position + player.ForwardVector * 0.9f - new GTA.Math.Vector3(0f, 0f, 0.9f));
                    break;
                case BagKind.Clothing: _closet.Discard(item.Key); break;
            }
        }

        /// <summary>Tira todo el montón del hueco.</summary>
        public void DropAll(BagItem item, Ped player)
        {
            if (item.Kind != BagKind.Stack) { Drop(item, player); return; }
            var thrown = _inventory.Slots.Take(item.Key, item.Count);
            _items.Drop(thrown, player.Position + player.ForwardVector * 0.9f - new GTA.Math.Vector3(0f, 0f, 0.9f));
        }

        /// <summary>Se desarma sin tirar el arma.</summary>
        public void Holster(Ped player) =>
            Function.Call(Hash.SET_CURRENT_PED_WEAPON, player, unchecked((uint)WeaponHash.Unarmed), true);

        /// <summary>Usa la llave de un edificio; verdadero si se ha gastado. Lo pone el arranque.</summary>
        public System.Func<int, Ped, bool> OpenSite;

        // Dentro del estuche: un accesorio, munición y, a veces, una pistola.
        private void OpenCase(Ped player)
        {
            var roller = new LootRoller(() => UltimoRefugio.Spawning.Spawn.Range(0f, 1f));
            var at = player.Position + player.ForwardVector * 0.8f;
            _items.Drop(roller.RollGroup(LootPlace.Police, LootGroup.Attachment, 0.6f), at);
            _items.Drop(roller.RollGroup(LootPlace.Police, LootGroup.Ammo, 0.6f), at);
            if (UltimoRefugio.Spawning.Spawn.Next(0, 100) < 35) _items.Drop(roller.RollGroup(LootPlace.Police, LootGroup.CommonGun, 0.6f), at);
            Notification.Show("Abres el estuche y dejas el contenido en el suelo.");
        }

        /// <summary>Se ha consumido o montado algo; la primera persona pone las manos.</summary>
        public Action<UltimoRefugio.FirstPerson.UseKind> Used;

        /// <summary>Marca un escondite en el mapa; lo pone el arranque.</summary>
        public System.Func<bool> RevealStash;

        private static bool StartCar(Ped player)
        {
            var car = World.GetClosestVehicle(player.Position, 6f);
            if (car == null || !car.Exists()) { Notification.Show("No hay ningún coche cerca."); return false; }
            car.LockStatus = VehicleLockStatus.Unlocked;
            car.IsEngineRunning = true;
            Notification.Show("La llave encaja: el coche arranca.");
            return true;
        }

        // Limpia o repara el arma de fuego que se empuña.
        private static bool Service(Ped player, bool parts)
        {
            uint weapon = Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player);
            var slot = UltimoRefugio.Weapons.WeaponNames.SlotOf(weapon);
            if (slot == UltimoRefugio.Weapons.WeaponSlot.None || slot == UltimoRefugio.Weapons.WeaponSlot.Melee)
            {
                Notification.Show("Empuña un arma de fuego.");
                return false;
            }
            if (UltimoRefugio.Weapons.WeaponWear.Get(weapon) >= 100) { Notification.Show("Esa arma está perfecta."); return false; }
            UltimoRefugio.Weapons.WeaponWear.Add(weapon, parts ? 100f : UltimoRefugio.Weapons.JamRule.KitRestore);
            Notification.Show(parts ? "Arma reparada." : "Arma limpia.");
            return true;
        }

        private void UseStack(int slot, Ped player)
        {
            var stack = _inventory.Slots[slot];
            if (stack == null) return;
            bool used;
            switch (stack.Def.Category)
            {
                case ItemCategory.Tool when stack.Def.Id == "gun_kit" || stack.Def.Id == "gun_parts":
                    if (!Service(player, stack.Def.Id == "gun_parts")) return;
                    used = true;
                    break;
                case ItemCategory.Special when UltimoRefugio.Stories.StoryTexts.Of(stack.Def.Id) != null:
                    Notification.Show(UltimoRefugio.Stories.StoryTexts.Of(stack.Def.Id));
                    return;
                case ItemCategory.Special when stack.Def.Id == "car_key":
                    if (!StartCar(player)) return;
                    used = true;
                    break;
                case ItemCategory.Special when stack.Def.Id == "map_stash":
                    if (!(RevealStash?.Invoke() ?? false)) { Notification.Show("El mapa no marca nada que no conozcas."); return; }
                    used = true;
                    break;
                case ItemCategory.Gear when stack.Def.Id == "gun_case":
                    OpenCase(player);
                    used = true;
                    break;
                case ItemCategory.Special when stack.Def.Id == "key_site":
                    if (!(OpenSite?.Invoke(stack.Charge - 1, player) ?? false)) return;
                    used = true;
                    break;
                case ItemCategory.Food when _needs.Food < 95f:
                    _needs.Eat(stack, player);
                    used = true;
                    break;
                case ItemCategory.Drink when _needs.Water < 95f:
                    _needs.Drink(stack, player);
                    used = true;
                    break;
                case ItemCategory.Medicine when stack.Def.Id == "antiseptic" && UltimoRefugio.Bag.Clothing.GarmentWear.AnyBloody:
                    UltimoRefugio.Bag.Clothing.GarmentWear.Wash();
                    player.ClearBloodDamage();
                    Notification.Show("Limpias la sangre de la ropa.");
                    used = true;
                    break;
                case ItemCategory.Medicine when player.Health < player.MaxHealth:
                    player.Health = Math.Min(player.MaxHealth, player.Health + Healing);
                    used = true;
                    break;
                case ItemCategory.Ammo:
                    if (!AmmoLoad.Load(stack.Def.Id, player)) { Notification.Show("No llevas un arma que use esa munición."); return; }
                    used = true;
                    break;
                case ItemCategory.Attachment:
                    if (!Attach(stack, player)) return;
                    used = true;
                    break;
                case ItemCategory.Weapon:
                    // Se saca antes para que la que estaba en la ranura tenga sitio donde ir.
                    _weapons.Equip(player, UltimoRefugio.Weapons.WeaponData.FromStack(_inventory.Slots.Take(slot, 1)));
                    return;
                case ItemCategory.Backpack:
                    if (!_gear.Equip(slot, player)) Notification.Show("Vacía antes la mochila puesta: no cabría lo que llevas.");
                    return;
                default:
                    Notification.Show("Ahora no hace falta.");
                    return;
            }
            if (!used) return;
            _inventory.Slots.Take(slot, 1);
            Used?.Invoke(stack.Def.Category == ItemCategory.Food ? UltimoRefugio.FirstPerson.UseKind.Eat
                : stack.Def.Category == ItemCategory.Drink ? UltimoRefugio.FirstPerson.UseKind.Drink
                : stack.Def.Category == ItemCategory.Medicine ? UltimoRefugio.FirstPerson.UseKind.Heal
                : UltimoRefugio.FirstPerson.UseKind.Tool);
        }

        // Un accesorio solo se monta en el arma de la mano si ese arma lo admite.
        private bool Attach(ItemStack stack, Ped player)
        {
            uint weapon = Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player);
            uint component = UltimoRefugio.Weapons.Attachments.ComponentFor(stack.Def.Id, weapon);
            if (weapon == 0 || component == 0)
            {
                Notification.Show("Este arma no admite ese accesorio.");
                return false;
            }
            if (Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON_COMPONENT, player, weapon, component))
            {
                Notification.Show("Ya lo lleva puesto.");
                return false;
            }
            Function.Call(Hash.GIVE_WEAPON_COMPONENT_TO_PED, player, weapon, component);
            return true;
        }

        private void Detach(uint component, Ped player)
        {
            uint weapon = Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player);
            var worn = UltimoRefugio.Weapons.Attachments.Worn(player, weapon).FirstOrDefault(w => w.Component == component);
            if (worn.ItemId == null) return;
            var back = new ItemStack(ItemCatalog.Get(worn.ItemId));
            if (!_inventory.Slots.TryAdd(back))
            {
                Notification.Show("No te cabe: haz sitio antes de quitarlo.");
                return;
            }
            Function.Call(Hash.REMOVE_WEAPON_COMPONENT_FROM_PED, player, weapon, component);
        }
    }
}
