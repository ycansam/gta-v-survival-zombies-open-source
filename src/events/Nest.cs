using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Menus;

namespace UltimoRefugio.Events
{
    /// <summary>Un nido a la vista: su amasijo, sus criadores, las crías que salen de él y la quema.</summary>
    internal sealed class Nest
    {
        private readonly Gore _gore;
        private readonly NestBuilder _builder;
        private readonly NestBreeders _breeders;
        private readonly NestBrood _brood;
        private readonly HoldConfirm _hold = new HoldConfirm();
        private NestFire _fire;

        public Nest(Vector3 position, int site, NestBreeders breeders, NestBrood brood)
        {
            Position = position;
            Tier = NestSettings.Tier(site);
            _gore = new Gore(position, 2, 18);
            _builder = new NestBuilder(position, NestLayout.Plan(site));
            _breeders = breeders;
            _brood = brood;
        }

        public NestTier Tier { get; }
        public bool Burning => _fire != null;
        public Vector3 Position { get; }
        public int Killed => _breeders.Killed;
        public int Required => _breeders.Required;
        private bool Open => _breeders.Remaining == 0;

        public void Draw(Ped player)
        {
            _gore.Draw(player);
            _builder.Step();
        }

        /// <returns>Criadores muertos en este fotograma.</returns>
        public int Watch(Ped player)
        {
            int fallen = _breeders.Update(player);
            _brood.Replace(player, !Burning && !Open);
            return fallen;
        }

        public void Breed(Ped player)
        {
            if (!Burning && !Open) _brood.Breed(player);
        }

        public void Remove()
        {
            _brood.Withdraw(Game.Player.Character);
            _fire?.Stop();
            _fire = null;
            _breeders.Remove();
            _builder.Remove();
            _gore.Remove();
        }

        public bool CanBurn(Ped player, int fuel) =>
            !Burning && Open && fuel >= NestSettings.FuelCost && player.Position.DistanceTo(Position) <= NestSettings.BurnReach;

        /// <summary>Etiqueta flotante y, sin criadores y con gasolina, el aviso de mantener para quemar.</summary>
        /// <returns>Verdadero al terminar el mantenido.</returns>
        public bool Present(Ped player, int fuel)
        {
            float distance = player.Position.DistanceTo(Position);
            bool close = distance <= NestSettings.StateRange;
            string state;
            float fraction = Required == 0 ? 1f : Killed / (float)Required;
            var color = System.Drawing.Color.FromArgb(255, 226, 90, 80);
            if (Burning) { state = "Ardiendo"; fraction = 1f; }
            else if (!Open) state = $"Criadores abatidos {Killed}/{Required}";
            else if (fuel < NestSettings.FuelCost) { state = close ? "Necesitas gasolina" : "Vulnerable"; color = System.Drawing.Color.FromArgb(255, 217, 164, 65); }
            else { state = "Listo para quemar"; color = System.Drawing.Color.FromArgb(255, 217, 164, 65); }
            if (distance <= NestSettings.LabelRange) NestLabel.Draw(Position, distance, "NIDO " + Tier.Name.ToUpperInvariant(), state, fraction, color);
            if (!CanBurn(player, fuel)) { _hold.Reset(); return false; }
            if (!UltimoRefugio.Ui.InteractionArbiter.Claim("nido", UltimoRefugio.Ui.InteractionArbiter.Vehicle, distance)) { _hold.Reset(); return false; }
            UltimoRefugio.Ui.WorldPrompt.Show("quemar nido", Position + new Vector3(0f, 0f, 1.2f), _hold.Progress);
            if (!_hold.Update(UltimoRefugio.Ui.InteractInput.Held)) return false;
            _hold.Reset();
            return true;
        }

        public void Ignite()
        {
            _fire = new NestFire(Position);
            _brood.Release();
            _hold.Reset();
        }

        /// <returns>Falso cuando el fuego ya se ha apagado.</returns>
        public bool BurnOn(Ped player)
        {
            Draw(player);
            return _fire != null && _fire.Update();
        }
    }
}
