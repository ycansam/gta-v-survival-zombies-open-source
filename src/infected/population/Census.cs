using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Un infectado sin cuerpo: solo dónde está y cómo es.</summary>
    internal sealed class Sleeper
    {
        public string Id = UltimoRefugio.Saves.PersistentId.New('z');
        public Vector3 At;
        /// <summary>Falso hasta que se busca su suelo de verdad, al acercarse alguien.</summary>
        public bool Placed, Dormant;
        /// <summary>De un grupo: se coloca junto a los suyos, sin irse cada uno a la calzada.</summary>
        public bool Huddled;
        /// <summary>Posición en <see cref="Census.Kinds"/>; -1, por decidir.</summary>
        public int Kind = -1;
        public int NotBefore;
        /// <summary>Tenía cuerpo al guardar: vuelve en su sitio y como estaba.</summary>
        public SleeperBody? Body;
    }

    /// <summary>Un trozo de mapa: los que esperan en él y cuántos de los suyos andan con cuerpo.</summary>
    internal sealed class Block
    {
        public readonly List<Sleeper> Waiting = new List<Sleeper>();
        public int Alive, NextRegrow;
    }

    /// <summary>
    /// El censo de todo el mapa visitado. Lejos, un infectado es solo un apunte; los que mueren se
    /// descuentan y la zona tarda en repoblarse.
    /// </summary>
    internal sealed class Census
    {
        public const float Size = 60f;
        private const int Spare = 2, SparseBelow = 40, DeathDelayMs = 60000;

        public static readonly InfectedKind[] Kinds =
            { InfectedKind.Walker, InfectedKind.Runner, InfectedKind.Brute, InfectedKind.Screamer };

        private readonly Dictionary<(int X, int Y), Block> _blocks = new Dictionary<(int, int), Block>();
        // De qué zona salió cada uno de los que tienen cuerpo.
        private readonly Dictionary<int, (int X, int Y)> _homes = new Dictionary<int, (int, int)>();

        public IEnumerable<KeyValuePair<(int X, int Y), Block>> Blocks => _blocks;

        public static (int X, int Y) Of(Vector3 at) =>
            ((int)System.Math.Floor(at.X / Size), (int)System.Math.Floor(at.Y / Size));

        public static Vector3 Middle((int X, int Y) id, float height) =>
            new Vector3((id.X + 0.5f) * Size, (id.Y + 0.5f) * Size, height);

        /// <summary>Cuántos caben en esa zona, con el alivio tras muertes repetidas.</summary>
        public static int Capacity((int X, int Y) id) =>
            Zones.Eased(
            DensitySettings.Increased(FullCapacity(id), Hash(id, 83492791, 40499) % 1000 / 1000f),
            Middle(id, 30f), Hash(id, 19349663, 83492791) % 1000 / 1000f);

        /// <summary>Cuántos caben de fábrica en esa zona; varía de una a otra.</summary>
        private static int FullCapacity((int X, int Y) id)
        {
            int quota = Zones.Quota(Middle(id, 30f));
            if (quota < SparseBelow) return Sparse(id, quota / 11f) + Group(id);
            int jitter = System.Math.Abs(id.X * 7 + id.Y * 13) % 3 - 1;
            return System.Math.Max(1, (int)System.Math.Round(quota / 11f) + jitter) + Group(id);
        }

        // Con menos de uno por zona, solo algunas tienen: siempre las mismas.
        private static int Sparse((int X, int Y) id, float expected)
        {
            int whole = (int)expected;
            float share = Hash(id, 73856093, 19349663) % 1000 / 1000f;
            return whole + (share < expected - whole ? 1 : 0);
        }

        /// <summary>Los que se suman en las zonas sueltas que tienen un grupo.</summary>
        private static int Group((int X, int Y) id)
        {
            int roll = Hash(id, 40499, 92821);
            if (roll % 1000 >= DensitySettings.GroupsPerThousand(Zones.At(Middle(id, 30f)))) return 0;
            return DensitySettings.GroupMin + roll / 1000 % (DensitySettings.GroupMax - DensitySettings.GroupMin + 1);
        }

        private static int Hash((int X, int Y) id, int a, int b) => ((id.X * a) ^ (id.Y * b)) & 0x7fffffff;

        public bool TryGet((int X, int Y) id, out Block block) => _blocks.TryGetValue(id, out block);

        public Block Open((int X, int Y) id)
        {
            if (!_blocks.TryGetValue(id, out var block)) _blocks[id] = block = new Block();
            return block;
        }

        /// <summary>Acaba de tomar cuerpo.</summary>
        public void Embodied(Ped ped, (int X, int Y) home)
        {
            _homes[ped.Handle] = home;
            Open(home).Alive++;
        }

        public void Died(Ped ped)
        {
            Block block;
            if (_homes.TryGetValue(ped.Handle, out var home))
            {
                _homes.Remove(ped.Handle);
                block = Open(home);
                block.Alive--;
            }
            else if (!ped.Exists() || !_blocks.TryGetValue(Of(ped.Position), out block)) return;
            block.NextRegrow = Game.GameTime + DeathDelayMs;
        }

        /// <summary>El juego lo ha retirado sin avisar: su zona lo repondrá.</summary>
        public void Lost(int handle)
        {
            if (!_homes.TryGetValue(handle, out var home)) return;
            _homes.Remove(handle);
            Open(home).Alive--;
        }

        /// <summary>Se queda sin cuerpo donde esté.</summary>
        public void Store(InfectedPed member)
        {
            var at = member.Ped.Position;
            Lost(member.Ped.Handle);
            var id = Of(at);
            var block = Open(id);
            // Un tope, para que las persecuciones no amontonen cientos en un sitio.
            int spare = Zones.Quota(Middle(id, 30f)) > 0 ? Spare : 0;
            if (block.Waiting.Count < Capacity(id) + spare) block.Waiting.Add(Snapshot(member));
        }

        public static Sleeper Snapshot(InfectedPed member) => new Sleeper
        {
            Id = member.Id, At = member.Ped.Position, Placed = true, Dormant = member.Dormant,
            Kind = System.Array.IndexOf(Kinds, member.Kind),
        };

        /// <summary>Apunte de uno con cuerpo para el guardado: además, modelo, rumbo y vida.</summary>
        public static Sleeper Photo(InfectedPed member)
        {
            var sleeper = Snapshot(member);
            var ped = member.Ped;
            var body = new SleeperBody { Model = ped.Model.Hash, Heading = ped.Heading, Health = ped.Health, MaxHealth = ped.MaxHealth };
            member.Describe(ref body);
            sleeper.Body = body;
            return sleeper;
        }

        public void Reset()
        {
            _blocks.Clear();
            _homes.Clear();
        }

        /// <summary>Añade un grupito sin colocar todavía.</summary>
        public static void Clump(Block block, (int X, int Y) id, int count, float height)
        {
            var middle = Spawn.Around(Middle(id, height), 0f, Size * 0.4f);
            bool dormant = Spawn.Next(0, 100) < 50;
            // Un grupo en descampado va junto; la mitad de las veces, en la carretera si pasa cerca.
            bool huddled = count >= DensitySettings.GroupMin && Group(id) > 0;
            if (huddled && Spawn.Next(0, 100) < 50 && Spawn.Road(middle, out var road, out _)
                && road.DistanceTo2D(middle) < Size) middle = road;
            for (int i = 0; i < count; i++)
                block.Waiting.Add(new Sleeper { At = Spawn.Around(middle, 0.5f, 6f), Dormant = dormant, Huddled = huddled });
        }

        public int Total => _blocks.Values.Sum(b => b.Waiting.Count);
    }
}
