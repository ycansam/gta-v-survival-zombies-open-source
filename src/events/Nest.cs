using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Infected;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events
{
    /// <summary>Un nido a la vista: su amasijo, su resistencia y las crías que salen de él.</summary>
    internal sealed class Nest
    {
        private const int StartBrood = 18, MaxBrood = 26, BirthMs = 7000;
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
        private int _nextBirth;
        private bool _populated;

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

        public Vector3 Position { get; }
        public int Health { get; private set; } = 100;
        public bool Built => _props.Count > 0;

        public void Draw(Ped player) => _gore.Draw(player);

        public void Damage(int amount) => Health = Math.Max(0, Health - amount);

        /// <summary>Ya hay un montón al descubrirlo; después solo van saliendo del propio nido.</summary>
        public void Breed(Ped player, Horde horde)
        {
            bool unseen = player.Position.DistanceTo(Position) > TooClose
                && !Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, Position.X, Position.Y, Position.Z + 1f, 3f);
            if (!_populated)
            {
                // De lejos no importa que se vea: aún no se distinguen apareciendo.
                if (!unseen && player.Position.DistanceTo(Position) < 120f) return;
                for (int i = horde.CountNear(Position, BroodRadius); i < StartBrood; i++) Birth(horde, 3f, BroodRadius);
                _populated = true;
                return;
            }
            if (Game.GameTime < _nextBirth || !unseen || horde.CountNear(Position, BroodRadius) >= MaxBrood) return;
            _nextBirth = Game.GameTime + BirthMs;
            Birth(horde, 0.5f, 2.5f);
        }

        public void Explode() =>
            Function.Call(Hash.ADD_EXPLOSION, Position.X, Position.Y, Position.Z, 3, 1f, true, false, 1f);

        public void Remove()
        {
            foreach (var prop in _props.Where(p => p.Exists())) prop.Delete();
            _props.Clear();
            _gore.Remove();
        }

        private void Birth(Horde horde, float min, float max)
        {
            var near = Spawn.Around(Position, min, max);
            if (!Spawn.Ground(near, out var point) || Math.Abs(point.Z - Position.Z) > 3f) return;
            horde.Add(World.CreateRandomPed(point), null, Spawn.Next(0, 100) < 60);
        }
    }
}
