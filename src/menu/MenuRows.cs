namespace UltimoRefugio.Menus
{
    /// <summary>Una fila del menú: lo que devuelve, cómo se ve y si borra progreso.</summary>
    internal sealed class MenuRow
    {
        public MenuChoice Choice;
        public string Label, Description, Icon, ConfirmText;
    }

    /// <summary>Filas del menú, en el orden en que se dibujan.</summary>
    internal static class MenuRows
    {
        public static readonly MenuRow[] All =
        {
            new MenuRow { Choice = MenuChoice.None, Label = "Seguir jugando", Description = "Cierra el menú", Icon = "mi_play" },
            new MenuRow { Choice = MenuChoice.Save, Label = "Guardar partida", Description = "Escribe el progreso ahora", Icon = "save" },
            new MenuRow { Choice = MenuChoice.Load, Label = "Cargar partida", Description = "Elige entre tus partidas guardadas", Icon = "mi_load",
                ConfirmText = "Se pierde lo jugado desde el último guardado." },
            new MenuRow { Choice = MenuChoice.NewGame, Label = "Nueva partida", Description = "Empieza de cero", Icon = "mi_new",
                ConfirmText = "Se borra la partida actual por completo." },
            new MenuRow { Choice = MenuChoice.Bag, Label = "Abrir la mochila", Description = "Inventario y equipo", Icon = "si_backpack" },
            new MenuRow { Choice = MenuChoice.Journal, Label = "Misiones", Description = "Registro de encargos (tecla M)", Icon = "mi_help" },
            new MenuRow { Choice = MenuChoice.Music, Label = "Música ambiente", Description = "Encender o apagar (tecla K)", Icon = "mi_play" },
            new MenuRow { Choice = MenuChoice.PersonalCar, Label = "Hacer mío este vehículo", Description = "El que estás ocupando", Icon = "mi_car" },
            new MenuRow { Choice = MenuChoice.DogToRefuge, Label = "Mandar al perro al refugio", Description = "Necesitas un refugio asignado", Icon = "mi_car" },
            new MenuRow { Choice = MenuChoice.Help, Label = "Ayuda", Description = "Controles y desatascos", Icon = "mi_help" },
        };

        private static readonly MenuRow Release = new MenuRow { Choice = MenuChoice.ReleaseCar, Label = "Dejar de ser mi vehículo",
            Description = "Este es tu vehículo", Icon = "mi_car" };

        private static readonly MenuRow Replace = new MenuRow { Choice = MenuChoice.PersonalCar, Label = "Hacer mío este vehículo",
            Description = "Sustituye al que tienes ahora", Icon = "mi_car" };

        /// <summary>Segunda página: la que abre «Ayuda».</summary>
        public static readonly MenuRow[] HelpPage =
        {
            new MenuRow { Choice = MenuChoice.Controls, Label = "Ayuda de controles", Description = "Teclas o botones en uso", Icon = "mi_help" },
            new MenuRow { Choice = MenuChoice.LeaveInterior, Label = "Salir del interior", Description = "Si estás atrapado dentro de un sitio", Icon = "mi_help" },
            new MenuRow { Choice = MenuChoice.SkipObjective, Label = "Saltar objetivo de la campaña", Description = "Si un objetivo se ha quedado atascado", Icon = "mi_help",
                ConfirmText = "Se da por cumplido el objetivo actual." },
            new MenuRow { Choice = MenuChoice.Limits, Label = "Diagnóstico de límites", Description = "Mostrar u ocultar reservas y memoria", Icon = "mi_help" },
            new MenuRow { Choice = MenuChoice.Stress, Label = "Prueba de estrés", Description = "Empezar o parar", Icon = "mi_help",
                ConfirmText = "El mundo del mod se para mientras dura. Puede cerrar el juego." },
            new MenuRow { Choice = MenuChoice.Back, Label = "Volver", Description = "Al menú", Icon = "mi_play" },
        };

        /// <summary>Filas de la página principal: la del vehículo solo yendo subido a uno.</summary>
        public static MenuRow[] Main(bool inVehicle, bool ridingOwn, bool hasCar) =>
            !inVehicle ? System.Array.FindAll(All, row => row.Choice != MenuChoice.PersonalCar)
            : !ridingOwn && !hasCar ? All
            : System.Array.ConvertAll(All, row => row.Choice != MenuChoice.PersonalCar ? row : ridingOwn ? Release : Replace);
    }
}
