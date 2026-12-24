using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Bag;
using UltimoRefugio.Events.Bandits;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Saves.Corpses
{
    /// <summary>
    /// Los cadáveres de la partida. Cuáles son se decide al guardar; lo que les queda se lee en cada escritura, así
    /// lo saqueado no vuelve aunque solo se apunte la mochila. Al cargar se levantan de pocos en pocos.
    /// </summary>
    internal sealed class CorpseLedger
    {
        private const int Max = 32, PerStep = 2;
        private const float Radius = 250f, BuildRadius = 150f;
        // Recién cargados aguantan al menos un minuto aunque ya fueran viejos.
        private const int MaxRestoredAgeMs = 60000;

        private readonly DeathDrops _drops;
        private readonly Searching _searching;
        private readonly List<(CorpseRecord Record, int Born)> _pending = new List<(CorpseRecord, int)>();
        private readonly Dictionary<int, (Ped Ped, int Model, int Born)> _tracked = new Dictionary<int, (Ped, int, int)>();

        private readonly Dictionary<int, string> _ids = new Dictionary<int, string>();

        public CorpseLedger(DeathDrops drops, Searching searching)
        {
            _drops = drops;
            _searching = searching;
        }

        public string SaveLine => "corpses=" + string.Join(",", _pending.Select(p => Aged(p.Record, p.Born))
            .Concat(_tracked.Values.Where(Alive).Select(Photo)).Select(r => r.Write()));

        public void Restore(IEnumerable<string> entries)
        {
            _pending.Clear();
            _tracked.Clear();
            _ids.Clear();
            foreach (var record in entries.Select(CorpseRecord.Read).Where(r => r != null)
                         .GroupBy(r => r.Id).Select(g => g.First()))
                _pending.Add((record, Game.GameTime - record.AgeSeconds * 1000));
        }

        /// <summary>Se llama al guardar: apunta qué cadáveres hay alrededor, los más cercanos primero.</summary>
        public void Capture(Ped player)
        {
            var at = player.Position;
            var found = World.GetAllPeds()
                .Where(p => p.Exists() && p.Handle != player.Handle && p.IsHuman && p.IsDead)
                .Select(p => (Ped: p, Model: p.Model.Hash, Born: BornOf(p)))
                .Select(c => (Live: c, Record: (CorpseRecord)null, c.Born, At: c.Ped.Position));
            var waiting = _pending.Select(p => (Live: default((Ped Ped, int Model, int Born)), p.Record, p.Born,
                At: new Vector3(p.Record.X, p.Record.Y, p.Record.Z)));
            var kept = CorpseRecord.Nearest(found.Concat(waiting).ToList(), c => c.At.DistanceTo(at), Max, Radius);
            _pending.Clear();
            _tracked.Clear();
            foreach (var corpse in kept)
                if (corpse.Record != null) _pending.Add((corpse.Record, corpse.Born));
                else _tracked[corpse.Live.Ped.Handle] = corpse.Live;
            // El juego reutiliza números: solo quedan los ids de los que siguen.
            foreach (int handle in _ids.Keys.Where(h => !_tracked.ContainsKey(h)).ToList()) _ids.Remove(handle);
        }

        public void Update(Ped player)
        {
            if (_pending.Count == 0) return;
            var at = player.Position;
            var near = CorpseRecord.Nearest(_pending, p => new Vector3(p.Record.X, p.Record.Y, p.Record.Z).DistanceTo(at),
                _pending.Count, BuildRadius);
            int made = 0;
            foreach (var entry in near)
            {
                if (made >= PerStep || !Pools.PedRoom) break;
                if (!Build(entry.Record, entry.Born)) continue;
                _pending.Remove(entry);
                made++;
            }
        }

        /// <summary>Al descartar la partida: los cuerpos del mundo se quitan o la recarga los duplicaría.</summary>
        public void Clear()
        {
            foreach (var corpse in _tracked.Values.Where(Alive)) corpse.Ped.Delete();
            _tracked.Clear();
            _pending.Clear();
            _ids.Clear();
        }

        // Falso si aún no se puede: sin modelo o sin suelo cargado.
        private bool Build(CorpseRecord record, int born)
        {
            var model = new Model(record.Model);
            if (!model.IsValid) return true;
            if (!model.IsLoaded)
            {
                model.Request();
                return false;
            }
            var at = new Vector3(record.X, record.Y, record.Z);
            if (!Spawn.Ground(at, out var ground)) return false;
            float z = Math.Abs(ground.Z - at.Z) < 1.5f ? ground.Z : at.Z - 0.2f;
            var ped = World.CreatePed(model, new Vector3(at.X, at.Y, z));
            model.MarkAsNoLongerNeeded();
            if (ped == null) return false;
            Pools.AddPed();
            ped.IsPersistent = true;
            ped.BlockPermanentEvents = true;
            ped.Heading = record.Heading;
            ped.Kill();
            Function.Call(Hash.SET_PED_MONEY, ped, 0);
            _drops.Restore(ped, record.Items.Select(LootEntry.Of)
                .Concat(record.Guns.Select(g => LootEntry.Gun((WeaponHash)g.Weapon, g.Ammo))));
            _searching.Restore(ped.Handle, record.WasSearched, record.WasRewarded);
            Arsenal.Restore(ped, record.Carried.Select(w => (WeaponHash)w));
            int age = Math.Min(Game.GameTime - born, MaxRestoredAgeMs);
            if (record.IsBandit) BanditRemains.Add(ped, age);
            else Leftovers.Keep(ped, age);
            _tracked[ped.Handle] = (ped, record.Model, Game.GameTime - age);
            _ids[ped.Handle] = record.Id;
            return true;
        }

        private int BornOf(Ped ped) => _tracked.TryGetValue(ped.Handle, out var known) && known.Model == ped.Model.Hash
            ? known.Born : Game.GameTime - (BanditRemains.AgeOf(ped.Handle) ?? Leftovers.AgeOf(ped.Handle) ?? 0);

        private CorpseRecord Photo((Ped Ped, int Model, int Born) corpse)
        {
            var ped = corpse.Ped;
            var at = ped.Position;
            var (searched, rewarded) = _searching.State(ped.Handle);
            var record = new CorpseRecord
            {
                Model = corpse.Model, X = at.X, Y = at.Y, Z = at.Z, Heading = ped.Heading,
                IsBandit = BanditRemains.Owns(ped), WasSearched = searched, WasRewarded = rewarded,
            };
            if (_ids.TryGetValue(ped.Handle, out var id)) record.Id = id;
            else _ids[ped.Handle] = record.Id;
            foreach (var entry in _drops.Peek(ped))
                if (entry.Weapon.HasValue) record.Guns.Add(((uint)entry.Weapon.Value, entry.Ammo));
                else record.Items.Add(entry.Stack);
            record.Carried.AddRange(Arsenal.Peek(ped).Select(w => (uint)w));
            return Aged(record, corpse.Born);
        }

        private static CorpseRecord Aged(CorpseRecord record, int born)
        {
            record.AgeSeconds = Math.Max(0, (Game.GameTime - born) / 1000);
            return record;
        }

        // El juego reutiliza los números de las entidades borradas: se comprueba también el modelo.
        private static bool Alive((Ped Ped, int Model, int Born) c) => c.Ped.Exists() && c.Ped.Model.Hash == c.Model && c.Ped.IsDead;
    }
}
