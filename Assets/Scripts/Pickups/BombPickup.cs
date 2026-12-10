using RailShooter.Player;

namespace RailShooter.Pickups
{
    /// <summary>Tercer objecte recollible: una bomba extra.</summary>
    public class BombPickup : Pickup
    {
        protected override void Apply(PlayerShip player) => player.Stats.AddBomb();
    }
}
