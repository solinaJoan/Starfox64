namespace RailShooter.Combat
{
    /// <summary>Entitats que reaccionen quan la nau del jugador les toca (pickups, obstacles, checkpoints...).</summary>
    public interface IPlayerContact
    {
        void OnPlayerContact(Player.PlayerShip player);
    }
}
