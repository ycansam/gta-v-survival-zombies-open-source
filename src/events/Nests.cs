using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Infected;
using UltimoRefugio.Resources;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Events
{
    /// <summary>Nidos repartidos por el mapa: crían hasta que se destruyen a tiros, golpes o fuego.</summary>
    internal sealed class Nests
    {
        private const int Cost = 2, BulletDamage = 7, BlowDamage = 9;
        private const float Reach = 3f, Show = 220f, Forget = 270f, HitRadius = 2f;

        private readonly Inventory _inventory;
        private readonly Community _community;
        private readonly Horde _horde;
        private readonly Dictionary<int, Blip> _blips = new Dictionary<int, Blip>();
        private readonly Dictionary<int, Nest> _live = new Dictionary<int, Nest>();
        private int _nextBlow;
        // Avisados de que están entrando en terreno de un nido.
        private readonly HashSet<int> _warned = new HashSet<int>();
        private const float Warn = 80f;

        public Nests(Inventory inventory, Community community, Horde horde)
        {
            _inventory = inventory;
            _community = community;
            _horde = horde;
        }

        public HashSet<int> Burned { get; } = new HashSet<int>();

        public void Mark()
        {
            foreach (int i in Enumerable.Range(0, NestSites.All.Length).Where(i => !Burned.Contains(i)))
            {
                var blip = World.CreateBlip(NestSites.All[i]);
                blip.Color = BlipColor.Red;
                blip.Scale = 1f;
                blip.Name = "Nido de infectados";
                blip.IsShortRange = false;
                _blips[i] = blip;
            }
        }

        public void Update(Ped player)
        {
            foreach (int i in _blips.Keys.ToList())
            {
                float distance = NestSites.All[i].DistanceTo(player.Position);
                if (_live.TryGetValue(i, out var nest))
                {
                    if (distance > Forget) Dismiss(i);
                    else nest.Breed(player, _horde);
                }
                else if (distance < Show) Build(i);
            }
        }

        /// <summary>Daño de este fotograma: balas, golpes y explosiones.</summary>
        public void Strike(Ped player)
        {
            var impact = player.LastWeaponImpactPosition;
            foreach (var pair in _live)
            {
                pair.Value.Draw(player);
                if (pair.Value.Position.DistanceTo(player.Position) > Warn) _warned.Remove(pair.Key);
                else if (_warned.Add(pair.Key)) GTA.UI.Notification.Show("~r~Huele a muerte.~s~ Hay un nido cerca.");
            }
            foreach (var pair in _live.ToList())
            {
                var at = pair.Value.Position;
                int damage = 0;
                if (impact != Vector3.Zero && impact.DistanceTo(at) < HitRadius) damage = BulletDamage;
                else if (Game.GameTime >= _nextBlow && player.IsInMeleeCombat && player.Position.DistanceTo(at) < Reach
                    && Game.IsControlJustPressed(Control.MeleeAttackLight))
                {
                    _nextBlow = Game.GameTime + 500;
                    damage = BlowDamage;
                }
                else if (Function.Call<bool>(Hash.IS_EXPLOSION_IN_SPHERE, -1, at.X, at.Y, at.Z, HitRadius)) damage = 100;
                if (damage == 0) continue;
                pair.Value.Damage(damage);
                if (pair.Value.Health == 0) Destroy(pair.Key);
                else GTA.UI.Screen.ShowSubtitle($"Nido: {pair.Value.Health}%", 1500);
            }
        }

        public bool InReach(Ped player) => Find(player) >= 0;

        public bool Burn(Ped player)
        {
            int i = Find(player);
            if (i < 0) return false;
            if (!_inventory.TakeMaterials(Cost))
            {
                GTA.UI.Notification.Show($"Quemar el nido cuesta {Cost} materiales. También puedes destrozarlo.");
                return true;
            }
            _live[i].Explode();
            Destroy(i);
            return true;
        }

        public void Clear()
        {
            foreach (var blip in _blips.Values.Where(b => b.Exists())) blip.Delete();
            _blips.Clear();
            foreach (int i in _live.Keys.ToList()) Dismiss(i);
        }

        private void Destroy(int i)
        {
            Burned.Add(i);
            Dismiss(i);
            _blips[i].Delete();
            _blips.Remove(i);
            _inventory.Food += 3;
            _inventory.Medicine += 2;
            _community.Cheer(15);
            GTA.UI.Notification.Show("Nido destruido. Recuperas comida y medicinas.");
        }

        private int Find(Ped player)
        {
            foreach (var pair in _live)
                if (pair.Value.Position.DistanceTo(player.Position) < Reach) return pair.Key;
            return -1;
        }

        private void Build(int i)
        {
            // Sin suelo cargado se reintenta al acercarse; nunca encima del jugador.
            var near = NestSites.All[i];
            var point = World.GetSafeCoordForPed(near, false, 16);
            if (point == Vector3.Zero && !Spawn.Road(near, out point, out _)) return;
            if (!Spawn.Ground(point, out point) || point.DistanceTo(Game.Player.Character.Position) < 10f) return;
            var nest = new Nest(point);
            if (!nest.Built) return;
            _live[i] = nest;
            _blips[i].Position = point;
        }

        private void Dismiss(int i)
        {
            _live[i].Remove();
            _live.Remove(i);
        }
    }
}
