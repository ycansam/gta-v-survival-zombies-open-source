using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Quien cae a manos de un infectado se levanta al poco convertido en uno más.</summary>
    internal sealed class Infection
    {
        private const int MinMs = 5000, MaxMs = 10000, RiseMs = 1500;
        private const float Forget = 160f;

        private readonly Dictionary<int, (Ped Body, int At)> _bodies = new Dictionary<int, (Ped, int)>();

        public void Bite(Ped victim)
        {
            if (victim == Game.Player.Character || _bodies.ContainsKey(victim.Handle)) return;
            _bodies[victim.Handle] = (victim, Game.GameTime + Spawn.Next(MinMs, MaxMs));
        }

        public void Update(Horde horde)
        {
            foreach (var pair in _bodies.ToList())
            {
                var (body, at) = pair.Value;
                if (Game.GameTime < at) continue;
                _bodies.Remove(pair.Key);
                if (!body.Exists() || body.Position.DistanceTo(Game.Player.Character.Position) > Forget) continue;
                Rise(body, horde);
            }
        }

        // El cadáver se sustituye por una copia con su misma cara y ropa.
        private static void Rise(Ped body, Horde horde)
        {
            // Del vehículo sale por un costado: dentro de la chapa saldría disparado.
            var position = body.CurrentVehicle is Vehicle car
                ? car.GetOffsetPosition(new GTA.Math.Vector3(-2.5f, 0f, 0.5f)) : body.Position;
            var risen = Function.Call<Ped>(Hash.CLONE_PED, body, false, false, true);
            if (risen == null || !risen.Exists()) return;
            body.Delete();
            risen.Position = position - new GTA.Math.Vector3(0f, 0f, 0.5f);
            horde.Add(risen);
            // Empieza en el suelo para que se le vea levantarse.
            Function.Call(Hash.SET_PED_TO_RAGDOLL, risen, RiseMs, RiseMs + 500, 0, false, false, false);
        }
    }
}
