using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Resources;
using UltimoRefugio.Spawning;
using UltimoRefugio.Scenario;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Refuges
{
    /// <summary>Base elegida: cura, produce y se mejora con materiales.</summary>
    internal sealed class Refuge
    {
        private const int HealAmount = 100;
        private const int GardenMs = 300000;
        private static readonly string[] Upgrades = { "Barricadas", "Enfermería", "Huerto" };

        private readonly Inventory _inventory;
        private readonly Community _community;
        private readonly List<Prop> _props = new List<Prop>();
        private Blip _blip;
        private int _nextHeal;
        private int _nextHarvest;

        public Refuge(Inventory inventory, Community community)
        {
            _inventory = inventory;
            _community = community;
        }

        public Vector3? Position { get; private set; }
        public int Level { get; private set; }
        public bool CanUpgrade => Level < Upgrades.Length;

        public bool Contains(Vector3 point) =>
            Position is Vector3 home && point.DistanceTo(home) < SurvivalSettings.RefugeRadius;

        public void Place(Vector3 position, int level = 0)
        {
            Clear();
            Position = position;
            Level = level;
            _blip = World.CreateBlip(position);
            _blip.Sprite = BlipSprite.Safehouse;
            _blip.Name = "Último Refugio";
            Fortify();
        }

        public string Upgrade()
        {
            if (Level >= Upgrades.Length) return "El refugio ya está completo.";
            int cost = (Level + 1) * 6;
            if (!_inventory.TakeMaterials(cost)) return $"{Upgrades[Level]} cuesta {cost} materiales.";
            string built = Upgrades[Level++];
            _community.Cheer(10);
            Fortify();
            return $"Construido: {built}.";
        }

        public void Update(Ped player)
        {
            if (Level >= 3 && Game.GameTime >= _nextHarvest)
            {
                if (_nextHarvest != 0) _inventory.Food++;
                _nextHarvest = Game.GameTime + GardenMs;
            }
            if (!Contains(player.Position) || Game.GameTime < _nextHeal) return;
            _nextHeal = Game.GameTime + (Level >= 2 ? 1000 : 3000);
            if (player.Health >= player.MaxHealth - 20) return;
            // Con médico en la comunidad, curarse no gasta medicinas.
            if (_community.Has(Skill.Medico) || _inventory.TakeMedicine())
            {
                player.Health = System.Math.Min(player.MaxHealth, player.Health + HealAmount);
                player.ClearBloodDamage();
            }
        }

        public void Clear()
        {
            if (_blip != null && _blip.Exists()) _blip.Delete();
            foreach (var prop in _props.Where(p => p.Exists())) prop.Delete();
            _props.Clear();
        }

        private int _builtLevel;

        // El recinto mejora con el nivel: chatarra, luego hormigón y al final contenedores.
        private void Fortify()
        {
            if (Level < 1 || !(Position is Vector3 home) || _builtLevel == Level && _props.Count > 0) return;
            // Dentro de un interior no se levanta recinto de muros: el propio interior es el refugio.
            if (Scenario.Indoors.At(home) != 0) return;
            foreach (var prop in _props.Where(p => p.Exists())) prop.Delete();
            _props.Clear();
            var styles = Level == 1 ? WallStyle.Civil : Level == 2
                ? new[] { WallStyle.Concrete, WallStyle.Wrecks } : WallStyle.Military;
            _props.AddRange(new Enclosure(home, 10f).Build(styles, Level));
            _builtLevel = Level;
        }
    }
}
