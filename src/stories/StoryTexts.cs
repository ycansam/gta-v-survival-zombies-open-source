using System.Collections.Generic;

namespace UltimoRefugio.Stories
{
    /// <summary>Lo que cuentan los objetos encontrados (datos puros, textos propios).</summary>
    internal static class StoryTexts
    {
        private static readonly Dictionary<string, string> Texts = new Dictionary<string, string>
        {
            ["note_clinic"] = "«Tercer turno seguido. Los de la planta dos ya no duermen ni hablan. He guardado vendas donde nadie mira.»",
            ["note_family"] = "«Mamá, salimos hacia el norte por la carretera del puerto. Si lees esto, no esperes a la noche.»",
            ["note_guard"] = "«02:14. Ruido en el almacén. 02:30. Era Tomás. Ya no era Tomás.»",
            ["note_radio"] = "«...repetimos: los puntos de evacuación del sur están cerrados. No respondan a los disparos...»",
            ["note_driver"] = "«Me quedan medio depósito y diecisiete palés de agua. La gente corre detrás del camión.»",
            ["note_soldier"] = "«Orden 7: abandonen el material pesado. Las cajas selladas no se cargan. Nadie vuelve a por ellas.»",
            ["photo"] = "En el dorso: «Del Perro, el último verano».",
            ["briefcase"] = "Contratos, facturas y una lista de nombres tachados.",
        };

        /// <summary>Nulo si el objeto no tiene nada que leer.</summary>
        public static string Of(string id) => Texts.TryGetValue(id, out var text) ? text : null;
    }
}
