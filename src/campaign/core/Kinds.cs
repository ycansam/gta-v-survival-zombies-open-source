namespace UltimoRefugio.Campaign
{
    /// <summary>Aspecto y bando de un personaje de la campaña.</summary>
    internal enum Role { Wife, Daniel, Marta, Director, Survivor, Scientist, Patient, Guard, Civilian, Intruder, Dog }

    /// <summary>Qué hace un personaje mientras nadie le ordena otra cosa.</summary>
    internal enum Act { Idle, Follow, Chores, WatchTv, Sit, LieDown, Bark, Scared, Fight, Flee, Attack, Hurt, Dead, Hug, Cry, Talk, Aim, Work }

    /// <summary>Sonidos puntuales y ambientales.</summary>
    internal enum Cue { Bark, Scream, Gunshots, Alarm, Zombies, Radio, Static, Heartbeat, Impact, Siren, Helicopter, Engine }

    /// <summary>Ambiente musical de una escena.</summary>
    internal enum Mood { None, Calm, Tension, Horror, Sad, Hope, Credits }
}
