using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Items;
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
        // Nido nuevo (interruptor «nidos_nuevos»): huevos rotos por nido, nidos ardiendo y el círculo del minimapa.
        private readonly Dictionary<int, int> _broken = new Dictionary<int, int>();
        private readonly List<Nest> _burning = new List<Nest>();
        private readonly Dictionary<int, Blip> _areas = new Dictionary<int, Blip>();
        private readonly NoiseSense _noise;
        private readonly NestReward _reward;
        // Avisados de que están entrando en terreno de un nido.
        private readonly HashSet<int> _warned = new HashSet<int>();
        private const float Warn = 80f;

        public Nests(Inventory inventory, Community community, Horde horde, NoiseSense noise, System.Action<ItemStack, Vector3> drop)
        {
            _noise = noise;
            _reward = new NestReward(inventory, drop);
            _inventory = inventory;
            _community = community;
            _horde = horde;
        }

        public HashSet<int> Burned { get; } = new HashSet<int>();

        private static bool Modern => Diagnostics.Switches.On("nidos_nuevos");

        /// <summary>Huevos rotos de cada nido aún en pie: «sitio:máscara».</summary>
        public string SaveLine => "nestegs=" + string.Join(",", _broken.Where(p => p.Value != 0 && !Burned.Contains(p.Key)).Select(p => p.Key + ":" + p.Value));

        public void RestoreEggs(IEnumerable<string> entries)
        {
            foreach (var entry in entries)
            {
                var parts = entry.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[0], out int site) && int.TryParse(parts[1], out int mask)) _broken[site] = mask;
            }
        }

        public void Mark()
        {
            foreach (var old in _blips.Values.Where(b => b.Exists())) old.Delete();
            _blips.Clear();
            if (NestSites.All.Length != NestSites.Count)
                Diagnostics.StuckLog.Trace($"[nidos] ERROR: hay {NestSites.All.Length} nidos y deben ser {NestSites.Count}");
            else Diagnostics.StuckLog.Trace($"[nidos] OK: {NestSites.Count} nidos, quemados {Burned.Count(b => b >= 0 && b < NestSites.Count)}");
            foreach (int i in Enumerable.Range(0, NestSites.All.Length).Where(i => !Burned.Contains(i)))
            {
                var blip = World.CreateBlip(NestSites.All[i]);
                Diagnostics.Discovery.Track(blip, NestSites.All[i]);
                blip.Sprite = BlipSprite.Dead;
                blip.Color = BlipColor.Orange;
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
            if (Modern) { StrikeModern(player, impact); return; }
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

        public bool InReach(Ped player) => !Modern && Find(player) >= 0;

        public bool Burn(Ped player)
        {
            if (Modern) return _live.Values.Any(n => n.Modern && n.CanBurn(player, _inventory.Fuel));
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
            foreach (var nest in _burning) nest.Remove();
            _burning.Clear();
            foreach (var blip in _areas.Values.Where(b => b.Exists())) blip.Delete();
            _areas.Clear();
            _broken.Clear();
        }

        private void StrikeModern(Ped player, Vector3 impact)
        {
            bool blow = Game.GameTime >= _nextBlow && player.IsInMeleeCombat && Game.IsControlJustPressed(Control.MeleeAttackLight);
            if (blow) _nextBlow = Game.GameTime + NestSettings.BlowCooldownMs;
            foreach (var pair in _live.ToList())
            {
                var nest = pair.Value;
                nest.Draw(player);
                if (nest.Position.DistanceTo(player.Position) > Warn) _warned.Remove(pair.Key);
                else if (_warned.Add(pair.Key)) GTA.UI.Notification.Show("~r~Huele a muerte.~s~ Hay un nido cerca.");
                if (nest.HitEggs(player, impact, blow) > 0)
                {
                    _broken[pair.Key] = nest.BrokenMask;
                    _noise.Emit(nest.Position, NestSettings.EggNoise, false, true);
                }
                if (nest.Present(player, _inventory.Fuel) && _inventory.Fuel >= NestSettings.FuelCost) Ignite(pair.Key, nest);
            }
            foreach (var nest in _burning.ToList())
                if (!nest.BurnOn(player))
                {
                    nest.Remove();
                    _burning.Remove(nest);
                }
        }

        private void Ignite(int i, Nest nest)
        {
            for (int n = 0; n < NestSettings.FuelCost; n++) _inventory.TakeFuel();
            nest.Ignite();
            _live.Remove(i);
            _burning.Add(nest);
            Burned.Add(i);
            _broken.Remove(i);
            RemoveBlips(i);
            _noise.Emit(nest.Position, NestSettings.BurnNoise, true, true);
            _community.Cheer(15);
            GTA.UI.Notification.Show("Nido quemado." + _reward.Give(nest.Tier, nest.Position + new Vector3(0f, 0f, 0.3f)));
        }

        private void RemoveBlips(int i)
        {
            if (_blips.TryGetValue(i, out var blip) && blip.Exists()) blip.Delete();
            _blips.Remove(i);
            if (_areas.TryGetValue(i, out var area) && area.Exists()) area.Delete();
            _areas.Remove(i);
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
            var nest = Modern ? new Nest(point, i, _broken.TryGetValue(i, out int mask) ? mask : 0) : new Nest(point);
            if (!nest.Built) return;
            _live[i] = nest;
            _blips[i].Position = point;
            if (!Modern) return;
            var area = World.CreateBlip(point, NestSettings.BlipRadius);
            area.Color = BlipColor.Orange;
            area.Alpha = 90;
            area.IsShortRange = true;
            _areas[i] = area;
        }

        private void Dismiss(int i)
        {
            _live[i].Remove();
            _live.Remove(i);
            if (_areas.TryGetValue(i, out var area) && area.Exists()) area.Delete();
            _areas.Remove(i);
        }
    }
}
