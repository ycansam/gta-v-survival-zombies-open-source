using UltimoRefugio.Ui;

namespace UltimoRefugio.Menus
{
    /// <summary>Texto de la ayuda de controles; solo los del dispositivo en uso.</summary>
    internal static class ControlsHelp
    {
        private static readonly string[] Pad =
        {
            "MANDO",
            "Cruceta derecha: actuar (saquear, registrar, reclutar, repostar, quemar nido)",
            "Mantener cruceta derecha donde se pueda: fijar o mejorar el refugio (barra en pantalla)",
            "Cruceta arriba: este menú. Cruceta abajo: mochila",
            "En el inventario: A usar, X tirar, Y dividir, LB mover, B cerrar",
            "Guardado: automático cada 3 minutos y desde este menú",
            "Conduciendo: mantener la cruceta derecha (faros) apaga o enciende el motor",
            "Subido a un vehículo, «Hacer mío este vehículo» lo marca en el mapa (solo uno).",
            "Mapa: verde comida, blanco medicinas, naranja armas, morado materiales,",
            "rojo nidos y enemigos, azul militares, amarillo campamentos.",
            "Zonas del mapa grande: verde pocos infectados, amarillo medio, naranja peligroso, rojo muy alto, azul nadie.",
        };

        private static readonly string[] Keyboard =
        {
            "TECLADO",
            "E: actuar (saquear, registrar, reclutar, repostar, quemar nido)",
            "B fijar refugio, N mejorarlo",
            "F5 guardar, F9 cargar, F10 apagar el mod",
            "H: este menú, I: mochila",
            "Conduciendo: Z apaga o enciende el motor",
            "En el inventario: Intro usar, Espacio tirar, Tab dividir, Q mover, Retroceso cerrar",
            "Subido a un vehículo, «Hacer mío este vehículo» lo marca en el mapa (solo uno).",
            "Mapa: verde comida, blanco medicinas, naranja armas, morado materiales,",
            "rojo nidos y enemigos, azul militares, amarillo campamentos.",
            "Zonas del mapa grande: verde pocos infectados, amarillo medio, naranja peligroso, rojo muy alto, azul nadie.",
        };

        public static string[] Lines => InputGlyphs.Pad ? Pad : Keyboard;
    }
}
