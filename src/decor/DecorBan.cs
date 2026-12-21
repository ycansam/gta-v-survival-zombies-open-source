namespace UltimoRefugio.Decor
{
    /// <summary>
    /// Modelos que no se colocan nunca como decorado. Tras añadir la vegetación nueva, el juego se cerró dos veces seguidas en el hilo de
    /// dibujado (`d3d11.dll` en la pila): entre los modelos aceptados había `proc_*` (arquetipos del sistema procedural del juego, no pensados
    /// para crearse como objeto) y `h4_prop_*` (DLC de Cayo Perico, con sus texturas en otro paquete).
    /// Los `*_nxg*` son parches de maleza de ~10 m de ancho pensados para el terreno, no para crearse en masa; los cierres siguientes
    /// (mismo punto del código del juego, en dos zonas distintas del mapa) cayeron justo tras crear decorado de ese tipo.
    /// </summary>
    internal static class DecorBan
    {
        public static bool Is(string name) =>
            UltimoRefugio.Diagnostics.Switches.Opt("vetos") && !string.IsNullOrEmpty(name) && (name.StartsWith("proc_") || name.StartsWith("h4_") || name.StartsWith("mph4_") || name.Contains("_nxg"));
    }
}
