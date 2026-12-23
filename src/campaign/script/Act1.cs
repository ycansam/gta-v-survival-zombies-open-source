namespace UltimoRefugio.Campaign
{
    /// <summary>Acto 1: el comienzo del fin (misiones 1 a 4).</summary>
    internal static class Act1
    {
        public static Mission AnOrdinaryNight()
        {
            var m = new Writer(1, "Una noche cualquiera", "Una noche cualquiera en casa");
            m.Do(s =>
            {
                s.Black(true, 0);
                s.Clock(22);
                s.Teleport(Places.Sofa);
                s.Actor("laura", Role.Wife, Places.Kitchen, Act.Chores);
                s.Actor("bruno", Role.Dog, Places.Living.Off(1.2f, -0.6f), Act.LieDown);
            });
            var cam = new Spot(-9.6f, -1440.2f, 32.4f);
            var street = new Spot(-27f, -1458f, 33.5f);
            m.Scene()
                .Shot(4f, s => { s.Music(Mood.Calm); s.Title("Strawberry, Los Santos", "Una noche cualquiera", 3.5f); })
                .Shot(1f, s => { s.Camera(cam, Places.Living, 55f, cam.Off(-1.5f, 0.4f), 9f); s.PlayerAct(Act.WatchTv); s.Black(false, 1500); })
                .Say(m.L(Writer.Wife, "¿Otra vez las noticias? Mañana madrugas, cariño."))
                .Say(m.L("Televisión", "...los disturbios se extienden por el sur de la ciudad. Testigos hablan de agresores que muerden..."))
                .Say(m.L(Writer.You, "Disturbios. Siempre es lo mismo en esta ciudad."))
                .Say(m.L("Televisión", "...las autoridades piden que nadie salga de casa. Repetimos: no salgan de..."), s => s.Sound(Cue.Static))
                .Shot(3f, s => { s.Order("bruno", Act.Bark, Places.Window); s.Sound(Cue.Bark); s.Music(Mood.Tension); })
                .Say(m.L(Writer.Wife, "Bruno nunca ladra así. ¿Qué le pasa?"))
                .Shot(3f, s => { s.Sound(Cue.Scream); s.Sound(Cue.Gunshots); s.Camera(Places.Living.Off(1f, 0f, 1.7f), Places.Window.Off(0f, 0f, 1.4f), 45f); })
                .Say(m.L(Writer.You, "Eso han sido disparos."), s => { s.PlayerAct(Act.Idle); s.Order("player", Act.Idle, Places.Window); })
                .Shot(1f, s =>
                {
                    s.Actor("civ1", Role.Civilian, Places.Street.Off(-14f, 0f), Act.Idle);
                    s.Actor("civ2", Role.Civilian, Places.Street.Off(-18f, 2f), Act.Idle);
                    s.Actor("inf1", Role.Intruder, Places.Street.Off(-30f, 0f), Act.Idle);
                    s.Actor("inf2", Role.Intruder, Places.Street.Off(-32f, 3f), Act.Idle);
                    s.Camera(street, Places.Street, 50f, street.Off(4f, 0f), 8f);
                })
                .Shot(5f, s =>
                {
                    s.Order("civ1", Act.Flee, Places.Street.Off(30f, 0f));
                    s.Order("civ2", Act.Flee, Places.Street.Off(30f, 3f));
                    s.Order("inf1", Act.Attack, Places.Street.Off(20f, 0f));
                    s.Order("inf2", Act.Attack, Places.Street.Off(20f, 3f));
                    s.Sound(Cue.Scream);
                })
                .Say(m.L(Writer.You, "Dios mío... se están comiendo a la gente."))
                .Say(m.L(Writer.Wife, "¡Cierra las puertas! ¡Ciérralo todo, ya!"), s =>
                {
                    s.Camera(cam, Places.DoorIn.Off(0f, 0f, 1.3f), 55f);
                    s.Order("laura", Act.Scared, Places.Living);
                })
                .Shot(2.5f, s => { s.Sound(Cue.Impact); s.Sound(Cue.Zombies, Places.DoorOut); s.Music(Mood.Horror); })
                .Shot(3f, s =>
                {
                    s.Actor("int1", Role.Intruder, Places.DoorIn, Act.Idle);
                    s.Actor("int2", Role.Intruder, Places.DoorIn.Off(1f, 0.3f), Act.Idle);
                    s.Order("int1", Act.Attack, Places.Living);
                    s.Order("int2", Act.Attack, Places.Living.Off(1.5f, 0f));
                    s.Sound(Cue.Impact);
                })
                .Say(m.L(Writer.You, "¡Atrás! ¡Fuera de mi casa! ¡Laura, corre!"), s => s.PlayerAct(Act.Fight))
                .Shot(2f, s =>
                {
                    s.Order("laura", Act.Flee, Places.Kitchen.Off(3f, 2f));
                    s.Order("bruno", Act.Flee, Places.DoorOut);
                    s.Sound(Cue.Bark);
                })
                .Say(m.L(Writer.Wife, "¡No! ¡No te dejo aquí! ...¡Levántate!"))
                .Shot(2.5f, s => { s.PlayerAct(Act.Hurt); s.Sound(Cue.Impact); s.Sound(Cue.Heartbeat); })
                .Shot(1.5f, s => { s.Black(true, 1200); s.Music(Mood.None); })
                .Shot(4f, s => { s.Sound(Cue.Zombies, Places.Living); s.Sound(Cue.Heartbeat); });
            m.Do(s => { foreach (var id in new[] { "laura", "bruno", "civ1", "civ2", "inf1", "inf2", "int1", "int2" }) s.Remove(id); s.Black(true, 0); }, false);
            return m.Mission;
        }

        public static Mission Waking()
        {
            var m = new Writer(2, "Despertar", "Despierta");
            m.Do(s =>
            {
                s.Clock(7);
                s.Teleport(Places.Living);
                s.PlayerAct(Act.LieDown);
                s.Music(Mood.Sad);
                s.Prop("sillarota", "prop_table_03_chr", Places.Living.Off(1.4f, 1f));
                s.Prop("basura", "prop_rub_binbag_03b", Places.Living.Off(-1.2f, -1.1f));
            }, false);
            m.Add(new Do(_ => { }, false) { Resume = Places.Living });
            m.Scene()
                .Shot(1f, s => { s.Camera(Places.Living.Off(1f, 1f, 2.4f), Places.Living.Off(0f, 0f, 0.2f), 45f); s.Black(false, 3000); })
                .Say(m.L(Writer.You, "Mi cabeza... ¿Qué hora es? ¿Qué ha pasado?"))
                .Shot(2f, s => s.PlayerAct(Act.Idle))
                .Say(m.L(Writer.You, "¿Laura? ¿Laura, estás aquí?"));
            m.Do(s => { s.Black(false, 500); s.PlayerAct(Act.Idle); }, false);
            m.Clue("Busca a Laura y pistas de lo que pasó",
                m.Found(Places.Kitchen, "registrar la cocina", m.L(Writer.You, "La comida está podrida. Esto no es de ayer... han pasado semanas.")),
                m.Found(Places.Bedroom, "mirar el dormitorio", m.L(Writer.You, "Falta su chaqueta y la mochila roja. Se vistió. Tuvo tiempo de irse.")),
                m.Found(Places.Window, "leer la nota junto a la ventana", m.L("Nota", "«No podía moverte. Voy a buscar ayuda. Sigue vivo, por favor. — L.»")));
            m.Talk(m.L(Writer.You, "Salió viva de aquí. Y yo voy a encontrarla."),
                m.L(Writer.You, "La puerta. Con cuidado... se oyen cosas fuera."));
            m.Do(s => { s.Zombies("m2", Places.Street.Off(45f, -4f), 3, 6f); s.Zombies("m2", Places.Street.Off(10f, -45f), 3, 6f); s.Music(Mood.Tension); });
            m.Use("Sal de la casa", Places.DoorIn, "salir de la casa");
            // La puerta del juego puede estar cerrada: se sale sin depender de ella.
            m.Do(s => s.Teleport(Places.DoorOut), false);
            m.Go("Aléjate sin que te vean", Places.Alley, 8f, true);
            return m.Mission;
        }

        public static Mission Rescue()
        {
            var m = new Writer(3, "El rescate", "Sal del barrio");
            m.Do(s => { s.Music(Mood.Tension); s.Zombies("caza", Places.Street.Off(35f, -20f), 7, 8f); });
            m.Add(new Do(_ => { }, false) { Resume = Places.Alley });
            m.Talk(m.L(Writer.You, "Me han oído. Tengo que salir del barrio."));
            m.Go("Busca una salida por el callejón", Places.Corner, 9f);
            m.Do(s => s.Zombies("caza", Places.Corner.Off(30f, -20f), 6, 6f));
            m.Go("¡Corre! No dejes que te alcancen", Places.Rescue, 8f);
            m.Do(s =>
            {
                s.Vehicle("furgo", "sandking", Places.RescueCar);
                s.Actor("daniel", Role.Daniel, Places.Rescue.Off(-5f, 2f), Act.Aim);
                s.Actor("marta", Role.Marta, Places.Rescue.Off(-4f, 5f), Act.Idle);
            });
            // Sin rehacerlo al reanudar: reaparecerían encima.
            m.Do(s => s.Zombies("acoso", Places.Rescue.Off(16f, -6f), 4, 3f), false);
            m.Scene(Places.Rescue)
                .Shot(1f, s => { s.Frame("player", 50f, 4f, 1.2f); s.PlayerAct(Act.Hurt); })
                .Say(m.L(Writer.You, "No... no, no, no. ¡Ayuda!"), s => s.Sound(Cue.Zombies, Places.Rescue))
                .Shot(2.5f, s => { s.Sound(Cue.Gunshots); s.Kill("caza"); s.Kill("acoso"); s.Order("daniel", Act.Aim, Places.Rescue.Off(16f, -6f)); s.Frame("daniel", 40f, 3f, 0.6f); })
                .Say(m.L(Writer.Daniel, "¡Al suelo! ¡No te muevas!"))
                .Say(m.L(Writer.Marta, "Sigue vivo. Venga, arriba, que vienen más."), s => { s.PlayerAct(Act.Idle); s.Frame("marta", 40f, 2.5f, 0.6f); })
                .Say(m.L(Writer.Daniel, "Si te han mordido, te bajas del coche andando. ¿Entendido?"), s => s.Frame("daniel", 45f, 3f, 0.6f, "player"))
                .Say(m.L(Writer.You, "No me han mordido. Busco a mi mujer..."))
                .Say(m.L(Writer.Daniel, "Luego. Sube."));
            m.Add(new Do(_ => { }, false) { Resume = Places.Rescue });
            m.Do(s => { s.Seat("daniel", "furgo", -1); s.Seat("marta", "furgo", 1); });
            m.Add(new Board { Goal = "Sube al vehículo de Daniel", Vehicle = "furgo" });
            m.Add(new Ride { Goal = "Escapando de la zona (mantén saltar para llegar)", Vehicle = "furgo", To = Places.RefugeCar, Speed = 24f, Timeout = 420f });
            return m.Mission;
        }

        public static Mission Shelter()
        {
            var m = new Writer(4, "El refugio", "El refugio");
            m.Do(s =>
            {
                s.Vehicle("furgo", "sandking", Places.RefugeCar);
                s.Actor("daniel", Role.Daniel, Places.RefugeDaniel, Act.Idle);
                s.Actor("marta", Role.Marta, Places.RefugeMarta, Act.Idle);
                s.Music(Mood.Calm);
            });
            m.Add(new Do(_ => { }, false) { Resume = Places.RefugeGate });
            m.Talk(m.L(Writer.Daniel, "Aquí no llegan. Un viñedo lejos de todo, con muros y agua."),
                m.L(Writer.Marta, "Entra. Estás en tu casa mientras cumplas las normas."));
            m.UseOn("Habla con Daniel", "daniel", Places.RefugeDaniel, "hablar con Daniel");
            m.Talk(m.L(Writer.Daniel, "Te lo diré claro: Los Santos ha caído. Han pasado tres semanas."),
                m.L(Writer.You, "¿Tres semanas? Mi mujer salió de casa aquella noche."),
                m.L(Writer.Daniel, "Entonces o está lejos o está muerta. No te voy a mentir."),
                m.L(Writer.You, "Está viva. Lo sé."));
            m.UseOn("Habla con Marta", "marta", Places.RefugeMarta, "hablar con Marta");
            m.Talk(m.L(Writer.Marta, "No le hagas caso. Perdió a su hermano la primera semana."),
                m.L(Writer.Marta, "Los primeros días hubo convoyes de evacuación. Algunos no eran del ejército."),
                m.L(Writer.You, "¿De quién eran, entonces?"),
                m.L(Writer.Marta, "Batas blancas, escoltas sin insignias. Ya lo averiguaremos. Ahora, descansa."));
            m.Use("Descansa un rato", Places.RefugeBed, "descansar");
            m.Do(s => { s.Black(true, 800); s.Clock(9); }, false);
            m.Add(new Wait { Seconds = 2f });
            m.Do(s => s.Black(false, 1200), false);
            m.Talk(m.L(Writer.Daniel, "Las normas: come y bebe, o caes. El ruido los atrae. De noche ven peor, pero son más."),
                m.L(Writer.Daniel, "Saquea lo que puedas, guárdalo en la mochila y fija tu propio refugio cuando tengas materiales."));
            m.Use("Coge tu equipo de la caja", Places.RefugeCrate, "coger el equipo");
            m.Do(s =>
            {
                s.Give("food_can", 3);
                s.Give("water_bottle", 3);
                s.Give("bandage", 3);
                s.Give("flashlight", 1);
                s.Give("ammo_pistol", 60);
                s.Arm("WEAPON_PISTOL", 24);
                s.Arm("WEAPON_BAT", 1);
                s.Notice("Has recibido tu primer equipo de supervivencia.");
            }, false);
            return m.Mission;
        }
    }
}
