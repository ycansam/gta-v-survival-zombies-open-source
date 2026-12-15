using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Camps
{
    /// <summary>Quienes reparten suministros: atienden su puesto y lo defienden si algo se acerca.</summary>
    internal sealed class Attendants
    {
        private const float DangerRadius = 6f;

        private sealed class Post
        {
            public Ped Ped;
            public Vector3 Spot;
            public string Activity;
            public bool Fighting, Placed, Asleep, Sleeps;
            public float Facing;
            public Bed Bed;
            public int NextOrder;
        }

        private readonly List<Post> _posts = new List<Post>();

        public IEnumerable<Ped> People => _posts.Select(p => p.Ped);

        public void Add(Ped ped, Vector3 spot, string activity, float facing, Bed bed, bool sleeps = true)
        {
            ped.BlockPermanentEvents = true;
            Arsenal.Settler(ped);
            _posts.Add(new Post { Ped = ped, Spot = spot, Activity = activity, Facing = facing, Bed = bed, Sleeps = sleeps });
        }

        public void Forget() => _posts.Clear();

        public void Update()
        {
            foreach (var post in _posts)
            {
                var ped = post.Ped;
                if (!ped.Exists() || ped.IsDead) continue;
                Function.Call(Hash.SET_CAN_ATTACK_FRIENDLY, ped, true, false);
                var player = Game.Player.Character;
                if (Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, ped, player, true))
                {
                    Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, ped);
                    ped.BlockPermanentEvents = false;
                    ped.Task.ClearAll();
                    ped.Task.FightAgainst(player);
                    post.Fighting = true;
                    post.NextOrder = Game.GameTime + 10000;
                    continue;
                }
                if (post.Fighting && Game.GameTime < post.NextOrder) continue;
                bool danger = Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ANY_PED, ped)
                    || World.GetNearbyPeds(ped, DangerRadius)
                        .Any(o => !o.IsDead && ped.GetRelationshipWithPed(o) == Relationship.Hate);
                if (danger) Defend(post);
                else if (Scenario.Night.Is && post.Sleeps) Sleep(post);
                else if (post.Fighting || !post.Placed && Game.GameTime >= post.NextOrder) Serve(post);
            }
        }

        private static void Defend(Post post)
        {
            Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, post.Ped);
            if (post.Fighting) return;
            post.Fighting = true;
            post.Ped.BlockPermanentEvents = false;
            post.Ped.Task.ClearAll();
            Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, post.Ped, DangerRadius * 2f, 0);
        }

        // De noche cierran el puesto y se acuestan detrás.
        private static void Sleep(Post post)
        {
            if (post.Asleep && !post.Fighting && Game.GameTime < post.NextOrder) return;
            post.Fighting = post.Placed = false;
            post.Asleep = true;
            post.NextOrder = Game.GameTime + 5000;
            if (Bedding.Lying(post.Ped)) return;
            post.Ped.BlockPermanentEvents = true;
            post.Ped.Task.ClearAll();
            if (post.Ped.Position.DistanceTo2D(post.Bed.At) > 3f)
                Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, post.Ped, post.Bed.At.X, post.Bed.At.Y, post.Bed.At.Z, 1f, -1, 0f, 0.3f);
            else Bedding.Lay(post.Ped, post.Bed);
        }

        private static void Serve(Post post)
        {
            // Al amanecer se levanta antes de volver a la mesa.
            if (post.Asleep)
            {
                post.Asleep = false;
                post.NextOrder = 0;
            }
            post.Fighting = false;
            post.NextOrder = Game.GameTime + 4000;
            post.Placed = true;
            post.Ped.BlockPermanentEvents = true;
            post.Ped.Task.ClearAll();
            // Vuelve andando si se alejó y se queda mirando hacia el campamento.
            if (post.Ped.Position.DistanceTo(post.Spot) > 1.5f)
            {
                Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, post.Ped, post.Spot.X, post.Spot.Y, post.Spot.Z, 1f, -1, 0f, 0.3f);
                post.Placed = false;
                return;
            }
            post.Ped.Heading = post.Facing;
            Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, post.Ped, post.Activity, 0, true);
        }
    }
}
