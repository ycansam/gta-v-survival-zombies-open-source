using GTA.Math;
using UltimoRefugio.Items;

namespace UltimoRefugio.Enterables
{
    /// <summary>Un sitio con puerta: dónde está, qué botín da y a qué interior lleva.</summary>
    internal sealed class EnterableSite
    {
        public string Id, Name;
        public LootPlace Place;
        public Vector3 Door;
        /// <summary>Verdadero si la z de la puerta aún se desconoce y se toma del suelo al acercarse.</summary>
        public bool DoorNeedsGround;
        /// <summary>Rareza del lugar, de 0 a 1: sube la parte de objetos raros.</summary>
        public float Quality;
        public int Infected;
        /// <summary>Interior propio o prestado; nulo si hay que buscar el real tras la puerta.</summary>
        public InteriorDef Interior;
        /// <summary>Interior al que lleva la puerta (SiteInteriors); no carga IPL al acercarse ni mueve la puerta.</summary>
        public InteriorDef Destination;
        public bool Generated;
        /// <summary>El juego ya deja entrar por esta puerta: sin flecha, aviso ni teletransporte (datos: directos.txt o columna directo).</summary>
        public bool Direct;
    }
}
