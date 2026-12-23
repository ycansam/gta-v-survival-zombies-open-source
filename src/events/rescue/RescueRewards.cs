using GTA;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Events.Rescue
{
    /// <summary>Lo que se gana (o se quita) con un socorro. Lo que no cabe en la mochila queda en el suelo.</summary>
    internal sealed class RescueRewards
    {
        private readonly Inventory _inventory;
        private readonly Community _community;
        private readonly System.Action<ItemStack, GTA.Math.Vector3> _drop;

        public RescueRewards(Inventory inventory, Community community, System.Action<ItemStack, GTA.Math.Vector3> drop)
        {
            _inventory = inventory;
            _community = community;
            _drop = drop;
        }

        public void Delivered(Ped player)
        {
            _community.Cheer(10);
            Give(player, ("scrap", 6), ("food_can", 3));
            UltimoRefugio.Ui.Notices.Good("Superviviente a salvo: te da sus provisiones.");
        }

        public void Robbed(Ped player)
        {
            _community.Cheer(-10);
            Give(player, ("scrap", 6), ("food_can", 3), ("water_bottle", 2), ("bandage", 1));
            UltimoRefugio.Ui.Notices.Warn("Le quitas lo que lleva. La moral del grupo baja.");
        }

        public void Lost() => _community.Cheer(-10);

        private void Give(Ped player, params (string Id, int Count)[] items)
        {
            bool dropped = false;
            foreach (var (id, count) in items)
            {
                var def = ItemCatalog.Get(id);
                if (def == null) continue;
                var stack = new ItemStack(def, count);
                if (_inventory.Slots.TryAdd(stack)) continue;
                _drop(stack, player.Position);
                dropped = true;
            }
            if (dropped) UltimoRefugio.Ui.Notices.Info("No te cabe todo: lo demás queda en el suelo.");
        }
    }
}
