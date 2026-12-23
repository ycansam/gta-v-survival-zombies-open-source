using System.Drawing;
using System.Windows.Forms;
using UltimoRefugio.Config;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Menus
{
    /// <summary>Una línea de la ayuda: acción, glifos de entrada y, en el mapa, un punto de color.</summary>
    internal struct HelpRow
    {
        public string Action;
        public Glyph[] Glyphs;
        public Color? Dot;
        public bool Note;
        public HelpRow(string action, params Glyph[] glyphs) { Action = action; Glyphs = glyphs; Dot = null; Note = false; }
        public static HelpRow Legend(string action, Color dot) => new HelpRow { Action = action, Glyphs = new Glyph[0], Dot = dot };
        public static HelpRow Info(string text) => new HelpRow { Action = text, Glyphs = new Glyph[0], Note = true };
    }

    internal struct HelpCard
    {
        public string Title;
        public HelpRow[] Rows;
        public HelpCard(string title, params HelpRow[] rows) { Title = title; Rows = rows; }
    }

    /// <summary>Datos de la ayuda de controles: tarjetas por categoría, con las teclas de <see cref="Controls"/> y solo las del dispositivo en uso.</summary>
    internal static class ControlsHelp
    {
        private static Glyph K(Keys k) => Glyph.Key(k);
        private static Glyph D(string arm) => Glyph.Dpad(arm);
        private static Glyph A => Glyph.Button("A", UiTheme.Good);
        private static Glyph B => Glyph.Button("B", UiTheme.Bad);
        private static Glyph X => Glyph.Button("X", UiTheme.Lifted);
        private static Glyph Y => Glyph.Button("Y", UiTheme.Accent);
        private static Glyph Lb => Glyph.Button("LB", UiTheme.Text);

        public static HelpCard[] Cards => InputGlyphs.Pad ? Pad() : Keyboard();

        private static HelpCard Map() => new HelpCard("Mapa",
            HelpRow.Legend("Comida", Color.FromArgb(255, 110, 190, 120)),
            HelpRow.Legend("Medicinas", Color.FromArgb(255, 240, 240, 240)),
            HelpRow.Legend("Armas", Color.FromArgb(255, 235, 140, 60)),
            HelpRow.Legend("Materiales", Color.FromArgb(255, 160, 100, 210)),
            HelpRow.Legend("Nidos y enemigos", Color.FromArgb(255, 226, 90, 80)),
            HelpRow.Legend("Militares", Color.FromArgb(255, 96, 140, 232)),
            HelpRow.Legend("Campamentos", Color.FromArgb(255, 235, 210, 70)),
            HelpRow.Info("Zonas: verde pocos, amarillo medio, naranja peligro, rojo muy alto"));

        private static HelpCard[] Keyboard() => new[]
        {
            new HelpCard("Movimiento",
                new HelpRow("Moverse por menús", Glyph.Key(InputGlyphs.Navigate)),
                new HelpRow("Aceptar", Glyph.Key(InputGlyphs.Accept)),
                new HelpRow("Cancelar", Glyph.Key(InputGlyphs.Cancel)),
                HelpRow.Info("Andar y correr: los de GTA")),
            new HelpCard("Inventario",
                new HelpRow("Mochila", K(Controls.Backpack)),
                new HelpRow("Usar", Glyph.Key(InputGlyphs.Accept)),
                new HelpRow("Tirar uno", Glyph.Key(InputGlyphs.Drop)),
                new HelpRow("Dividir montón", Glyph.Key(InputGlyphs.Split)),
                new HelpRow("Mover o fundir", Glyph.Key(InputGlyphs.Move)),
                new HelpRow("Filtrar / ordenar", Glyph.Key(InputGlyphs.Filter + " / " + InputGlyphs.Sort)),
                new HelpRow("Cerrar", Glyph.Key(InputGlyphs.Cancel))),
            new HelpCard("Interacción",
                new HelpRow("Actuar: saquear, hablar", K(Controls.Interact)),
                new HelpRow("Menú y ayuda", K(Controls.Menu)),
                new HelpRow("Mantener: llamar al perro", K(Controls.DogCall)),
                new HelpRow("Mantener: salir de un interior", K(Controls.Interact))),
            new HelpCard("Vehículos",
                new HelpRow("Faros", K(Controls.Headlights)),
                new HelpRow("Motor", K(Controls.Engine)),
                new HelpRow("Reparar y repostar", K(Controls.Repair)),
                new HelpRow("Mantener: hacer mío", K(Controls.ClaimCar))),
            new HelpCard("Combate",
                new HelpRow("Equipar armas", K(Controls.Backpack)),
                new HelpRow("Linterna (si la tienes)", K(Controls.Flashlight)),
                HelpRow.Info("Apuntar y disparar: los de GTA")),
            new HelpCard("Supervivencia",
                new HelpRow("Fijar refugio", K(Controls.PlaceRefuge)),
                new HelpRow("Mejorar refugio", K(Controls.UpgradeRefuge)),
                new HelpRow("Guardar", K(Controls.Save)),
                new HelpRow("Cargar", K(Controls.Load)),
                new HelpRow("Apagar el mod", K(Controls.Toggle))),
            Map(),
            new HelpCard("Especiales",
                new HelpRow("Filtro de noche", K(Controls.NightFilter)),
                new HelpRow("Depuración", K(Controls.Debug)),
                new HelpRow("Altura de tiendas", K(Controls.RaiseTents), K(Controls.LowerTents))),
        };

        private static HelpCard[] Pad() => new[]
        {
            new HelpCard("Movimiento",
                new HelpRow("Moverse por menús", D("up"), D("down")),
                new HelpRow("Aceptar", A),
                new HelpRow("Cancelar", B),
                HelpRow.Info("Andar y correr: los de GTA")),
            new HelpCard("Inventario",
                new HelpRow("Mochila", D("down")),
                new HelpRow("Usar", A),
                new HelpRow("Tirar uno", X),
                new HelpRow("Dividir montón", Y),
                new HelpRow("Mover o fundir", Lb),
                new HelpRow("Cerrar", B)),
            new HelpCard("Interacción",
                new HelpRow("Actuar: saquear, hablar", D("right")),
                new HelpRow("Menú y ayuda", D("up")),
                new HelpRow("Mantener: llamar al perro", D("right")),
                new HelpRow("Mantener: salir de un interior", D("right"))),
            new HelpCard("Vehículos",
                new HelpRow("Faros", D("right")),
                new HelpRow("Mantener: motor", D("right")),
                new HelpRow("Mantener: hacer mío", D("right"))),
            new HelpCard("Combate",
                new HelpRow("Equipar armas", D("down")),
                new HelpRow("Linterna (si la tienes)", D("left")),
                HelpRow.Info("Apuntar y disparar: los de GTA")),
            new HelpCard("Supervivencia",
                new HelpRow("Mantener: fijar refugio", D("right")),
                new HelpRow("Mantener: mejorar", D("right")),
                new HelpRow("Guardar y cargar", D("up")),
                HelpRow.Info("Autoguardado cada 3 minutos")),
            Map(),
            new HelpCard("Especiales",
                HelpRow.Info("Filtro de noche,"),
                HelpRow.Info("depuración y altura de tiendas:"),
                HelpRow.Info("solo con teclado")),
        };
    }
}
