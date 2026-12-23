namespace UltimoRefugio.FirstPerson
{
    /// <summary>Preferencias del jugador. En las intensidades, 0 = apagado y 1 = normal.</summary>
    internal sealed class FirstPersonSettings
    {
        public bool Enabled = true;
        public float HeadBob = 1f, Sway = 1f, Shakes = 1f, Breath = 1f, Injury = 1f, Lean = 1f, Vehicle = 1f, Sound = 0.6f;
        /// <summary>0 = respuesta inmediata; 1 = transiciones muy suaves.</summary>
        public float Smoothing = 0.5f;
        public bool Gestures = true, MovementStates = true;
        public float MoveRate = 1.08f, SprintRate = 1.12f;
        public string Walk = "move_m@brave";
        public float LightHit = 0.35f, HeavyHit = 0.8f, Hurt = 0.5f, Daze = 0.5f;
        /// <summary>0 cabeza, 1 mano, 2 pecho.</summary>
        public int TorchMount;
        /// <summary>0 fría, 1 neutra, 2 cálida.</summary>
        public int TorchTone = 1;
        public float TorchPower = 1f;

        /// <summary>Perfil «inmersivo»: todo a valor normal.</summary>
        public void Immersive()
        {
            Enabled = true;
            HeadBob = Sway = Shakes = Breath = Injury = Lean = Vehicle = 1f;
            Smoothing = 0.5f;
            Sound = 0.6f;
            Gestures = MovementStates = true;
        }

        /// <summary>Perfil «estable»: cámara quieta, para quien se maree o quiera precisión.</summary>
        public void Stable()
        {
            Immersive();
            HeadBob = Lean = Breath = 0f;
            Sway = Shakes = Injury = Vehicle = 0.25f;
            Smoothing = 0.75f;
        }
    }
}
