using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Infected;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events
{
    /// <summary>Crea un criador junto a su nido: cuerpo propio, atado al sitio y duro de matar.</summary>
    internal sealed class BreederFactory
    {
        // CPED_CONFIG_FLAG_DisableWrithe: no se quedan retorciéndose en el suelo.
        private const int NoWrithe = 281;
        private readonly Horde _horde;

        public BreederFactory(Horde horde) => _horde = horde;

        /// <param name="plain">Tras varios fallos vale cualquier cuerpo, para que el nido no se quede sin criador.</param>
        public Ped Create(Vector3 nest, Vector3 point, bool plain)
        {
            var ped = plain ? World.CreateRandomPed(point) : Dressed(point);
            if (ped == null) return null;
            Pools.AddPed();
            var member = _horde.Add(ped, InfectedKind.Breeder, false);
            member.Tether = new Tether(nest);
            member.Trail.Home = nest;
            Harden(ped);
            return ped;
        }

        public void Remove(Ped ped) => _horde.Remove(ped);

        // Nulo mientras el modelo se está cargando.
        private static Ped Dressed(Vector3 point)
        {
            var model = BreederSettings.Models.Select(n => new Model(n)).FirstOrDefault(m => m.IsValid && m.IsInCdImage);
            if (!model.IsInCdImage) return World.CreateRandomPed(point);
            model.Request();
            if (!model.IsLoaded) return null;
            var ped = World.CreatePed(model, point);
            if (ped == null) return null;
            Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, ped);
            model.MarkAsNoLongerNeeded();
            return ped;
        }

        // Sin muerte de un tiro en la cabeza ni caídas; la vida ya la pone su tipo.
        private static void Harden(Ped ped)
        {
            ped.Armor = BreederSettings.Armor;
            ped.CanSufferCriticalHits = false;
            ped.CanRagdoll = false;
            Function.Call(Hash.SET_PED_CAN_RAGDOLL_FROM_PLAYER_IMPACT, ped, false);
            Function.Call(Hash.SET_PED_CONFIG_FLAG, ped, NoWrithe, true);
        }
    }
}
