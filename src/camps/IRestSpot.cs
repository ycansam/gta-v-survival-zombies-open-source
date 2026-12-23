using GTA;

namespace UltimoRefugio.Camps
{
    /// <summary>Dónde se duerme: lo que cuesta y qué impide o corta el sueño.</summary>
    internal interface IRestSpot
    {
        int Price { get; }

        /// <summary>Texto de la barra mientras se duerme el jugador.</summary>
        string Label { get; }

        /// <summary>Por qué no se puede empezar; nulo si se puede.</summary>
        string Refusal(Ped player);

        /// <summary>Por qué se corta antes de dormirse; nulo si sigue.</summary>
        string Interruption(Ped player);
    }
}
