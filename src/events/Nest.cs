using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Infected;
using UltimoRefugio.Menus;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events
{
    /// <summary>Un nido a la vista: su amasijo, su resistencia y las crías que salen de él.</summary>
    internal sealed class Nest
    {
        private const int BirthMs = 7000;
        private static readonly int StartBrood = Config.DensitySettings.Reduced(18), MaxBrood = Config.DensitySettings.Reduced(26);
        private const float BroodRadius = 25f, TooClose = 35f;
        private static readonly (string Model, float Distance)[] Pieces =
        {
            ("prop_alien_egg_01", 0f), ("prop_alien_egg_01", 0.8f), ("prop_alien_egg_01", 1f),
            ("v_ind_cfcarcass1", 1.6f), ("xm_prop_body_bag", 2f), ("prop_rub_binbag_sd_01", 1.8f),
            ("prop_rub_binbag_sd_01", 2.3f), ("xm_prop_body_bag", 2.6f),
            ("prop_alien_egg_01", 1.4f), ("prop_alien_egg_01", 1.9f), ("prop_alien_egg_01", 2.4f),
            ("v_ind_cfcarcass2", 3f), ("v_ind_cfcarcass3", 3.6f), ("prop_rub_cage01a", 4f), ("prop_rub_cage01b", 5f),
            ("prop_rub_matress_03", 3.4f), ("prop_bucket_01a", 2.8f), ("prop_rub_couch04", 5.5f),
            ("prop_rub_binbag_sd_02", 4.4f), ("prop_rub_tyre_dam1", 6f), ("xm_prop_body_bag", 4.8f),
            ("prop_beach_fire", 6.5f),
        };

        private readonly List<Prop> _props = new List<Prop>();
        private readonly Gore _gore;
        private int _nextBirth, _pending;
        private bool _populated;
        // Nido nuevo (interruptor «nidos_nuevos»): piezas por fotograma, huevos rompibles y fuego.
        private readonly NestBuilder _builder;
        private readonly NestEggs _eggs;
        private readonly HoldConfirm _hold = new HoldConfirm();
        private NestFire _fire;
        private readonly string _noun;

        public Nest(Vector3 position)
        {
            Position = position;
            _gore = new Gore(position);
            for (int i = 0; i < Pieces.Length; i++)
            {
                double angle = i * 2.4;
                var at = position + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * Pieces[i].Distance;
                var prop = Spawn.Prop(Pieces[i].Model, at, i * 47f);
                if (prop != null) _props.Add(prop);
            }
        }

        /// <summary>Nido nuevo: el principal rodeado de huevos que hay que romper antes de poder quemarlo.</summary>
        public Nest(Vector3 position, int site, int brokenMask)
        {
            Position = position;
            Tier = NestSettings.Tier(site);
            _gore = new Gore(position, 2, 18);
            var plan = NestLayout.Plan(site);
            _noun = plan.Noun;
            _builder = new NestBuilder(position, plan, brokenMask);
            _eggs = new NestEggs(_builder, plan.EggCount, brokenMask);
        }

        public NestTier Tier { get; }
        public bool Modern => _builder != null;
        public int BrokenMask => _eggs.Mask;
        public bool Burning => _fire != null;
        public Vector3 Position { get; }
        public int Health { get; private set; } = 100;
        public bool Built => Modern || _props.Count > 0;

        public void Draw(Ped player)
        {
            _gore.Draw(player);
            _builder?.Step();
        }

        public void Damage(int amount) => Health = Math.Max(0, Health - amount);

        /// <summary>Ya hay un montón al descubrirlo; después solo van saliendo del propio nido.</summary>
        public void Breed(Ped player, Horde horde)
        {
            if (Modern) { BreedSpread(player, horde); return; }
            bool unseen = player.Position.DistanceTo(Position) > TooClose
                && !Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, Position.X, Position.Y, Position.Z + 1f, 3f);
            if (!_populated)
            {
                // De lejos no importa que se vea: aún no se distinguen apareciendo.
                if (!unseen && player.Position.DistanceTo(Position) < 120f) return;
                for (int i = horde.CountNear(Position, BroodRadius); i < Eased(StartBrood); i++) Birth(horde, 3f, BroodRadius);
                _populated = true;
                return;
            }
            if (Game.GameTime < _nextBirth || !unseen || horde.CountNear(Position, BroodRadius) >= Eased(MaxBrood)) return;
            _nextBirth = Game.GameTime + BirthMs;
            Birth(horde, 0.5f, 2.5f);
        }

        public void Explode() =>
            Function.Call(Hash.ADD_EXPLOSION, Position.X, Position.Y, Position.Z, 3, 1f, true, false, 1f);

        public void Remove()
        {
            _fire?.Stop();
            _fire = null;
            _builder?.Remove();
            foreach (var prop in _props.Where(p => p.Exists())) prop.Delete();
            _props.Clear();
            _gore.Remove();
        }

        /// <summary>Como Breed, pero la cría inicial sale de una en una, y solo si hay sitio.</summary>
        private void BreedSpread(Ped player, Horde horde)
        {
            if (Burning || !Pools.HordeRoom || Game.GameTime < _nextBirth) return;
            bool unseen = player.Position.DistanceTo(Position) > TooClose
                && !Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, Position.X, Position.Y, Position.Z + 1f, 3f);
            if (!_populated)
            {
                if (!unseen && player.Position.DistanceTo(Position) < 120f) return;
                _pending = Math.Max(0, Eased(StartBrood) - horde.CountNear(Position, BroodRadius));
                _populated = true;
            }
            if (_pending > 0)
            {
                _pending--;
                _nextBirth = Game.GameTime + NestSettings.BirthStepMs;
                Birth(horde, 3f, BroodRadius);
                return;
            }
            if (!unseen || horde.CountNear(Position, BroodRadius) >= Eased(MaxBrood)) return;
            _nextBirth = Game.GameTime + BirthMs;
            Birth(horde, 0.5f, 2.5f);
        }

        /// <returns>Huevos rotos en este fotograma.</returns>
        public int HitEggs(Ped player, Vector3 impact, bool blow) => _eggs.Hit(player, impact, blow);

        public bool CanBurn(Ped player, int fuel) =>
            !Burning && _eggs.Open && fuel >= NestSettings.FuelCost && player.Position.DistanceTo(Position) <= NestSettings.BurnReach;

        /// <summary>Etiqueta flotante y, con el nido a la vista de las llamas (3 rotos y gasolina), el aviso de mantener para quemar.</summary>
        /// <returns>Verdadero al terminar el mantenido.</returns>
        public bool Present(Ped player, int fuel)
        {
            float distance = player.Position.DistanceTo(Position);
            bool close = distance <= NestSettings.StateRange;
            string state;
            float fraction = _eggs.Needed == 0 ? 1f : Math.Min(1f, _eggs.Broken / (float)_eggs.Needed);
            var color = System.Drawing.Color.FromArgb(255, 226, 90, 80);
            if (Burning) { state = "Ardiendo"; fraction = 1f; }
            else if (!_eggs.Open) state = close ? $"Destruye {_eggs.Needed} {_noun} ({_eggs.Broken}/{_eggs.Needed})" : $"Protegido {_eggs.Broken}/{_eggs.Needed}";
            else if (fuel < NestSettings.FuelCost) { state = close ? "Necesitas gasolina" : "Vulnerable"; color = System.Drawing.Color.FromArgb(255, 217, 164, 65); }
            else { state = "Listo para quemar"; color = System.Drawing.Color.FromArgb(255, 217, 164, 65); }
            if (distance <= NestSettings.LabelRange) NestLabel.Draw(Position, distance, "NIDO " + Tier.Name.ToUpperInvariant(), state, fraction, color);
            if (!CanBurn(player, fuel)) { _hold.Reset(); return false; }
            if (!UltimoRefugio.Ui.InteractionArbiter.Claim("nido", UltimoRefugio.Ui.InteractionArbiter.Vehicle, distance)) { _hold.Reset(); return false; }
            UltimoRefugio.Ui.WorldPrompt.Show("quemar nido", Position + new Vector3(0f, 0f, 1.2f), _hold.Progress);
            if (!_hold.Update(Game.IsControlPressed(Control.Context))) return false;
            _hold.Reset();
            return true;
        }

        public void Ignite()
        {
            _fire = new NestFire(Position);
            _hold.Reset();
        }

        /// <returns>Falso cuando el fuego ya se ha apagado.</returns>
        public bool BurnOn(Ped player)
        {
            Draw(player);
            return _fire != null && _fire.Update();
        }

        private int Eased(int brood) => Scenario.Zones.Eased(brood, Position);

        private void Birth(Horde horde, float min, float max)
        {
            var near = Spawn.Around(Position, min, max);
            if (!Spawn.Ground(near, out var point) || Math.Abs(point.Z - Position.Z) > 3f) return;
            var ped = World.CreateRandomPed(point);
            if (ped == null) return;
            if (Modern) Pools.AddPed();
            horde.Add(ped, null, Spawn.Next(0, 100) < 60);
        }
    }
}
