using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Interiors.Loot
{
    /// <summary>
    /// Busca puntos válidos dentro de un interior: sobre los muebles del registro, en el suelo de una habitación
    /// o, si el interior no se conoce, alrededor del jugador. Todo se comprueba con rayos: superficie plana,
    /// dentro del mismo interior y sin nada pegado.
    /// </summary>
    internal sealed class SpotFinder
    {
        private const IntersectFlags Solid = (IntersectFlags)(1 | 16);
        private static readonly Vector3[] Sides = { new Vector3(1f, 0f, 0f), new Vector3(-1f, 0f, 0f), new Vector3(0f, 1f, 0f), new Vector3(0f, -1f, 0f) };
        private readonly MloLayout _layout;

        public SpotFinder(MloLayout layout) => _layout = layout;

        public MloShape Shape(uint hash) => _layout.Get(hash);

        /// <summary>Prueba un candidato al azar; devuelve falso si no es válido (se vuelve a intentar con otro).</summary>
        public bool TryFind(int handle, MloShape shape, PlannedItem item, Random random, Vector3 player, IList<Vector3> placed, out Vector3 spot)
        {
            spot = Vector3.Zero;
            bool known = shape != null && (shape.Spots.Count > 0 || shape.Rooms.Count > 0);
            Vector3 from, to;
            if (!known) { if (!Around(player, random, out from, out to)) return false; }
            else if (item.Furniture && Furniture(handle, shape, item.Room, random, out from, out to)) { }
            else if (!Floor(handle, shape, item.Room, random, out from, out to)) return false;
            return Validate(handle, from, to, placed, out spot);
        }

        private static bool Furniture(int handle, MloShape shape, int room, Random random, out Vector3 from, out Vector3 to)
        {
            from = to = Vector3.Zero;
            var spots = shape.Spots.Where(s => s.Room == room).ToList();
            if (spots.Count == 0) spots = shape.Spots;
            if (spots.Count == 0) return false;
            Vector3 at = ToWorld(handle, spots[random.Next(spots.Count)].Local);
            from = at + new Vector3(0f, 0f, 0.4f);
            to = at - new Vector3(0f, 0f, 0.6f);
            return true;
        }

        private static bool Floor(int handle, MloShape shape, int room, Random random, out Vector3 from, out Vector3 to)
        {
            from = to = Vector3.Zero;
            MloRoomBox box = shape.Rooms.FirstOrDefault(r => r.Index == room) ?? shape.Rooms.FirstOrDefault(r => r.Index > 0) ?? shape.Rooms.FirstOrDefault();
            if (box == null) return false;
            float x = box.Min.X + 0.3f + (float)random.NextDouble() * Math.Max(0.1f, box.Max.X - box.Min.X - 0.6f);
            float y = box.Min.Y + 0.3f + (float)random.NextDouble() * Math.Max(0.1f, box.Max.Y - box.Min.Y - 0.6f);
            float z = box.Min.Z + Math.Min(2.5f, box.Max.Z - box.Min.Z);
            from = ToWorld(handle, new Vector3(x, y, z));
            to = from - new Vector3(0f, 0f, 3f);
            return true;
        }

        /// <summary>Interior desconocido: 16 direcciones desde el jugador, entre 1,5 y 8 m.</summary>
        private static bool Around(Vector3 player, Random random, out Vector3 from, out Vector3 to)
        {
            double angle = random.Next(16) * Math.PI / 8.0;
            float distance = 1.5f + (float)random.NextDouble() * 6.5f;
            from = player + new Vector3((float)Math.Cos(angle) * distance, (float)Math.Sin(angle) * distance, 1f);
            to = from - new Vector3(0f, 0f, 3f);
            return true;
        }

        private static Vector3 ToWorld(int handle, Vector3 local) =>
            Function.Call<Vector3>(Hash.GET_OFFSET_FROM_INTERIOR_IN_WORLD_COORDS, handle, local.X, local.Y, local.Z);

        private static bool Validate(int handle, Vector3 from, Vector3 to, IList<Vector3> placed, out Vector3 spot)
        {
            spot = Vector3.Zero;
            RaycastResult hit = Cast(from, to);
            if (!hit.DidHit || hit.SurfaceNormal.Z <= 0.8f) return false;
            Vector3 p = hit.HitPosition;
            if (Indoors.At(p + new Vector3(0f, 0f, 0.05f)) != handle) return false;
            if (placed.Any(o => o.DistanceTo(p) < InteriorLootSettings.MinSeparation)) return false;
            Vector3 low = p + new Vector3(0f, 0f, 0.15f);
            foreach (Vector3 side in Sides)
                if (Cast(low, low + side * 0.25f).DidHit) return false;
            spot = p;
            return true;
        }

        private static RaycastResult Cast(Vector3 a, Vector3 b) => World.Raycast(a, b, Solid, Game.Player.Character);
    }
}
