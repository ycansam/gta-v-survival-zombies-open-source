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
            new MenuRow { Choice = MenuChoice.Load, Label = "Cargar última partida", Description = "Vuelve al último guardado", Icon = "mi_load",
                ConfirmText = "Se pierde lo jugado desde el último guardado." },
            new MenuRow { Choice = MenuChoice.Customize, Label = "Cambiar personaje", Description = "Creador de personaje", Icon = "mi_person" },
            new MenuRow { Choice = MenuChoice.NewGame, Label = "Nueva partida", Description = "Empieza de cero", Icon = "mi_new",
                ConfirmText = "Se borra la partida actual por completo." },
            new MenuRow { Choice = MenuChoice.Bag, Label = "Abrir la mochila", Description = "Inventario y equipo", Icon = "si_backpack" },
            new MenuRow { Choice = MenuChoice.PersonalCar, Label = "Hacer mío este vehículo", Description = "Solo si vas subido a uno", Icon = "mi_car" },
            new MenuRow { Choice = MenuChoice.DogToRefuge, Label = "Mandar al perro al refugio", Description = "Necesitas un refugio asignado", Icon = "mi_car" },
            new MenuRow { Choice = MenuChoice.LeaveInterior, Label = "Salir del interior", Description = "Si estás atrapado dentro de un sitio", Icon = "mi_help" },
            new MenuRow { Choice = MenuChoice.Help, Label = "Ayuda de controles", Description = "Teclas o botones en uso", Icon = "mi_help" },
        };
    }
}
