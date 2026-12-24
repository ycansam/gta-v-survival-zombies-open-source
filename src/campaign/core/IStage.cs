namespace UltimoRefugio.Campaign
{
    /// <summary>
    /// Todo lo que la campaña necesita del mundo. En juego lo cumple <c>GtaStage</c>; en la simulación, un doble.
    /// Las órdenes de reparto son de «estado deseado»: se pueden repetir y el escenario crea las cosas cuando el sitio está cargado.
    /// </summary>
    internal interface IStage
    {
        // ---- consultas
        float Now { get; }
        Spot Player { get; }
        bool PlayerIn(string vehicle);
        bool UsePressed(Spot at, string prompt, float radius);
        bool SkipRequested();
        bool HostilesCleared(string group);
        Spot WhereIs(string id);
        /// <summary>El personaje, vehículo u objeto está creado en el mundo.</summary>
        bool Exists(string id);
        bool Inside(Spot at);
        /// <summary>El sitio pisable más cercano a ese punto (las coordenadas del guion son aproximadas).</summary>
        Spot Settle(Spot at);

        // ---- reparto
        void Actor(string id, Role role, Spot at, Act act);
        void Order(string id, Act act, Spot? to = null);
        void Vehicle(string id, string model, Spot at);
        void Seat(string actor, string vehicle, int seat);
        void Drive(string vehicle, Spot to, float speed);
        /// <summary>Lleva un vehículo a otro sitio (viaje saltado).</summary>
        void Bring(string vehicle, Spot at);
        void Remove(string id);
        void Zombies(string group, Spot at, int count, float radius);
        void Guards(string group, Spot at, int count, float radius);
        void Kill(string group);
        void Prop(string id, string model, Spot at);
        void ClearCast();
        /// <summary>Apunta dónde están el jugador, los vehículos y los enemigos de la misión.</summary>
        void Capture(ResumeMark mark);
        /// <summary>Tras rehacer el reparto, deja vehículos y enemigos como estaban.</summary>
        void Rebuild(ResumeMark mark);

        // ---- jugador y mundo
        void Teleport(Spot at);
        void Clock(int hour);
        void Give(string item, int count);
        void Arm(string weapon, int ammo);
        void PlayerAct(Act act);

        // ---- presentación
        void Objective(string text);
        void Marker(Spot? at);
        void Notice(string text);
        void Say(string lineId, string speaker, string text, float seconds);
        void Sound(Cue cue, Spot? at = null);
        void Music(Mood mood);
        void SceneBegin(Spot? mark);
        void SceneEnd();
        void Camera(Spot from, Spot lookAt, float fov, Spot? moveTo = null, float seconds = 0f);
        /// <summary>Plano de un personaje (o de dos, con <paramref name="with"/>) donde esté de verdad; "player" es el jugador.</summary>
        void Frame(string id, float fov, float distance, float height, string with = null);
        void Follow(string id, float distance, float height);
        void Black(bool black, int ms);
        void Title(string title, string subtitle, float seconds);
        void Log(string text);
    }
}
