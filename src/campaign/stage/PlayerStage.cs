using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>Lo que la campaña le hace al jugador: moverlo, animarlo y darle equipo.</summary>
    internal sealed class PlayerStage
    {
        private const int InteriorMs = 3000;

        private readonly Inventory _inventory;
        private readonly WorldItems _ground;

        private readonly SpotSettler _settler;
        private int _pinned;

        public PlayerStage(Inventory inventory, WorldItems ground, SpotSettler settler)
        {
            _settler = settler;
            _inventory = inventory;
            _ground = ground;
        }

        public void Teleport(Vector3 at)
        {
            var player = Game.Player.Character;
            if (player.IsInVehicle()) player.Task.ClearAllImmediately();
            player.IsPositionFrozen = true;
            try
            {
                int started = Game.GameTime;
                UltimoRefugio.Interiors.InteriorOpener.Open(at);
                int interior = Indoors.At(at);
                bool ready = Pin(interior);
                Place(player, at);
                StuckLog.Trace($"campaña: teleport ({at.X:0.0},{at.Y:0.0},{at.Z:0.0}) interior={interior} " +
                    $"listo={(ready ? "sí" : "no")} {Game.GameTime - started} ms");
            }
            finally { player.IsPositionFrozen = false; }
        }

        public void Release() => Unpin();

        // El interior se sujeta en memoria antes de dejar al jugador dentro.
        private bool Pin(int interior)
        {
            if (interior != _pinned) Unpin();
            if (interior == 0) return true;
            Function.Call(Hash.PIN_INTERIOR_IN_MEMORY, interior);
            _pinned = interior;
            int give = Game.GameTime + InteriorMs;
            while (Game.GameTime < give && !Function.Call<bool>(Hash.IS_INTERIOR_READY, interior)) Script.Wait(50);
            return Function.Call<bool>(Hash.IS_INTERIOR_READY, interior);
        }

        private void Unpin()
        {
            if (_pinned != 0) Function.Call(Hash.UNPIN_INTERIOR, _pinned);
            _pinned = 0;
        }

        private void Place(Ped player, Vector3 at)
        {
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
            player.Position = at;
            for (int i = 0; i < 60 && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, player); i++) Script.Wait(50);
            var grounded = CastDirector.Snap(_settler.Settle(at));
            player.PositionNoOffset = grounded + new Vector3(0f, 0f, 1f);
        }

        public void Act(Campaign.Act act, Vector3? to)
        {
            var player = Game.Player.Character;
            if (act == Campaign.Act.Idle && !to.HasValue) { player.Task.ClearAllImmediately(); return; }
            ActorMoves.Apply(player, act, to, false);
        }

        public void Give(string item, int count)
        {
            var def = ItemCatalog.Get(item);
            if (def == null) return;
            var stack = new ItemStack(def, count);
            // Sin hueco en la mochila queda a tus pies.
            if (!_inventory.Slots.TryAdd(stack)) _ground.Drop(stack, Game.Player.Character.Position);
        }

        public void Arm(string weapon, int ammo) =>
            Game.Player.Character.Weapons.Give((WeaponHash)Game.GenerateHash(weapon), ammo, true, true);
    }
}
