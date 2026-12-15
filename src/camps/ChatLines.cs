namespace UltimoRefugio.Camps
{
    /// <summary>Lo que cuenta la gente. Las frases de cada tema se dicen por orden.</summary>
    internal static class ChatLines
    {
        public static readonly string[] Guard =
        {
            "No bajes la guardia al salir. El ruido de los disparos los trae.",
            "Desde los contenedores se les ve venir. Lo malo es cuando vienen de dos lados.",
            "Si vuelves con alguno pegado a los talones, grita antes de llegar.",
            "Los silenciadores valen su peso en comida. Sin ruido, ni se enteran.",
            "Aquí se duerme porque alguien no lo hace. Hoy me toca a mí.",
        };

        public static readonly string[] Night =
        {
            "De noche corren más y aguantan más. Si puedes, quédate dentro.",
            "No consigo pegar ojo. Cada golpe en la chapa me parece uno de ellos.",
            "Habla bajo, que hay gente durmiendo.",
            "Cuando amanece vuelven a estar torpes. Yo esperaría.",
        };

        public static readonly string[] Hurt =
        {
            "Tienes mala cara. Que te miren en la enfermería antes de salir.",
            "Estás sangrando. Cúrate, que así no llegas lejos.",
        };

        public static readonly string[] Threat =
        {
            "¡Ahora no! ¡Hay uno ahí cerca!",
            "¿Los oyes? Prepara algo.",
        };

        /// <summary>Cada vecino tiene su historia y cuenta siempre la suya.</summary>
        public static readonly string[][] Stories =
        {
            new[]
            {
                "Yo conducía un autobús. El de la entrada no era el mío, pero se le parece.",
                "El primer día llevé a gente hasta que no pude pasar. Desde entonces voy a pie.",
                "Si encuentras un depósito con algo dentro, no lo dejes. La gasolina no vuelve a fabricarse.",
            },
            new[]
            {
                "Teníamos una tienda en el barrio. La vaciaron en una tarde.",
                "Mira en los maleteros. La gente salió con lo que pudo y mucho se quedó allí.",
                "Los materiales aquí son dinero. Con ellos se consigue casi cualquier cosa en los puestos.",
            },
            new[]
            {
                "Antes era enfermera. Ahora coso heridas con lo que hay.",
                "Guarda siempre una medicina para ti. Luego dirás que exageraba.",
                "Si a alguien le muerden, a los pocos segundos se levanta. No te quedes mirando.",
            },
            new[]
            {
                "Mi hermano salió a buscar agua hace una semana. Sigo mirando la entrada.",
                "Sin agua se aguanta mucho menos que sin comida. No salgas seco.",
                "Si ves a alguien por ahí que no dispare primero, a lo mejor solo tiene hambre.",
            },
            new[]
            {
                "Yo arreglaba tejados. Ahora levanto barricadas con lo primero que pillo.",
                "Coches, contenedores, neveras viejas. Todo lo que pese sirve.",
                "Los nidos hay que quemarlos. Mientras sigan ahí, no dejan de salir.",
            },
            new[]
            {
                "Dicen que en las dos fortalezas grandes no se pueden ni ver. Ten cuidado a quién ayudas.",
                "El ejército promete mucho y reparte poco. Aun así, mejor cerca de ellos que lejos.",
                "Aquí nadie pregunta qué hacías antes. Solo si sabes hacer algo ahora.",
            },
        };
    }
}
