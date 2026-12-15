using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Camps
{
    /// <summary>Que la gente del campamento vaya y venga en lugar de quedarse clavada.</summary>
    internal sealed class CampLife
    {
        private readonly float _radius, _leash;

        public CampLife(float radius = 10f, float leash = 12.5f)
        {
            _radius = radius;
            _leash = leash;
        }

        private List<Vector3> _stalls = new List<Vector3>();
        // Solo cosas que se hacen sin herramientas ni muebles.
        private static readonly string[] Activities =
        {
            "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_HANG_OUT_STREET", "WORLD_HUMAN_DRINKING", "WORLD_HUMAN_AA_COFFEE",
            "WORLD_HUMAN_STAND_IMPATIENT",
        };

        // Sitios fijos junto a la hoguera: quién ocupa cada uno.
        private readonly List<(Vector3 At, string Activity)> _spots = new List<(Vector3, string)>();
        private readonly Dictionary<int, int> _taken = new Dictionary<int, int>();

        private readonly List<(Ped Ped, int NextAt)> _residents = new List<(Ped, int)>();

        public IEnumerable<Ped> People
        {
            get { foreach (var resident in _residents) yield return resident.Ped; }
        }

        /// <summary>Delante de cada puesto, donde se paran a comprar.</summary>
        public void SetStalls(List<Vector3> fronts) => _stalls = fronts;

        public void SetFire(Vector3 fire)
        {
            _spots.Clear();
            _taken.Clear();
            for (int i = 0; i < 4; i++)
            {
                double angle = i * System.Math.PI / 2;
                _spots.Add((fire + new Vector3((float)System.Math.Cos(angle), (float)System.Math.Sin(angle), 0f) * 1.8f,
                    "WORLD_HUMAN_STAND_FIRE"));
            }
            _spots.Add((fire + new Vector3(2.8f, 1.5f, 0f), "WORLD_HUMAN_MUSICIAN"));
        }

        private List<Bed> _beds = new List<Bed>();

        /// <summary>Una por vecino, siempre la misma.</summary>
        public void SetBeds(List<Bed> beds) => _beds = beds;

        // Va andando hasta su cama y se tumba; si algo le despierta, después vuelve.
        private void Sleep(Ped ped, int index)
        {
            if (index >= _beds.Count || Bedding.Lying(ped)) return;
            var bed = _beds[index];
            Release(ped);
            if (ped.Position.DistanceTo2D(bed.At) > 3f) Walk(ped, bed.At, 1f);
            else Bedding.Lay(ped, bed);
        }

        private (Vector3 Center, float Radius)? _roam;

        /// <summary>Además de su rincón, dan paseos largos por todo el recinto.</summary>
        public void SetRoam(Vector3 center, float radius) => _roam = (center, radius);

        public void Add(Ped ped) => _residents.Add((ped, 0));

        public void Forget()
        {
            _residents.Clear();
            _taken.Clear();
        }

        public void Update(Vector3 center)
        {
            for (int i = 0; i < _residents.Count; i++)
            {
                var (ped, nextAt) = _residents[i];
                if (!ped.Exists() || ped.IsDead || ped.IsInCombat || ped.IsFleeing || ped.IsRunning || ped.IsSprinting || Game.GameTime < nextAt) continue;
                _residents[i] = (ped, Game.GameTime + Spawn.Next(6000, 16000));
                if (Scenario.Night.Is)
                {
                    Sleep(ped, i);
                    continue;
                }
                ped.Task.ClearAll();
                Release(ped);
                // La mitad de las veces pasea; si no, se entretiene con algo donde está.
                int roll = Spawn.Next(0, 100);
                // Quien se aleja vuelve: fuera del cerco no pinta nada.
                if (ped.Position.DistanceTo2D(_roam?.Center ?? center) > (_roam?.Radius ?? _leash)) Walk(ped, center, 1.5f);
                else if (_roam is var (home, radius) && roll >= 45 && roll < 85)
                {
                    Walk(ped, Spawn.Around(home, 6f, radius * 0.85f), 1f, 45000);
                    _residents[i] = (ped, Game.GameTime + Spawn.Next(30000, 45000));
                }
                else if (roll < 20 && _stalls.Count > 0) Shop(ped, center, _stalls[Spawn.Next(0, _stalls.Count)]);
                else if (roll < 35 && Sit(ped, center)) continue;
                else if (roll < 45) Visit(ped);
                else if (roll < 65)
                    Function.Call(Hash.TASK_WANDER_IN_AREA, ped, center.X, center.Y, center.Z, _radius, 2f, 3f);
                else
                    Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped, Activities[Spawn.Next(0, Activities.Length)], 0, true);
            }
        }

        private static void Walk(Ped ped, Vector3 to, float speed, int timeout = 20000) =>
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, to.X, to.Y, to.Z, speed, timeout, 0.5f, 0, 0f);

        // Va al puesto, se planta mirando al vendedor y regatea un rato.
        private static void Shop(Ped ped, Vector3 center, Vector3 stall) =>
            GoAndDo(ped, stall, stall - center, "WORLD_HUMAN_STAND_IMPATIENT");

        private bool Sit(Ped ped, Vector3 fire)
        {
            int spot = Spawn.Next(0, _spots.Count + 1) - 1;
            if (spot < 0 || _taken.ContainsKey(spot)) return false;
            _taken[spot] = ped.Handle;
            GoAndDo(ped, _spots[spot].At, fire - _spots[spot].At, _spots[spot].Activity);
            return true;
        }

        private void Release(Ped ped)
        {
            foreach (var spot in new List<int>(_taken.Keys))
                if (_taken[spot] == ped.Handle) _taken.Remove(spot);
        }

        // Llega andando, se gira hacia lo que mira y hace lo suyo.
        private static void GoAndDo(Ped ped, Vector3 to, Vector3 look, string activity)
        {
            float heading = (float)(System.Math.Atan2(look.Y, look.X) * 180.0 / System.Math.PI) - 90f;
            var sequence = new TaskSequence();
            // Con persona 0 las órdenes se apuntan en la secuencia abierta.
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, 0, to.X, to.Y, to.Z, 1f, 20000, 0.5f, 0, 0f);
            Function.Call(Hash.TASK_ACHIEVE_HEADING, 0, heading, 2000);
            Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, 0, activity, 0, true);
            sequence.Close();
            ped.Task.PerformSequence(sequence);
            sequence.Dispose();
        }

        // Se acerca a otro a charlar.
        private void Visit(Ped ped)
        {
            var other = _residents[Spawn.Next(0, _residents.Count)].Ped;
            if (other == ped || !other.Exists() || other.IsDead) return;
            Function.Call(Hash.TASK_GO_TO_ENTITY, ped, other, -1, 1.5f, 1f, 1073741824f, 0);
            Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, ped, "GENERIC_HI", "SPEECH_PARAMS_STANDARD");
        }
    }
}
