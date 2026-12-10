using RailShooter.Core;
using RailShooter.Player;
using UnityEngine;

namespace RailShooter.Pickups
{
    /// <summary>"Laser upgrade": làser simple → doble → doble potenciat. Si ja és al màxim, dona escut.</summary>
    public class LaserUpgrade : Pickup
    {
        [SerializeField] private int shieldIfMaxed = 25;

        protected override void Apply(PlayerShip player)
        {
            if (GameSession.UpgradeLaser())
            {
                AudioManager.Play(Sfx.LaserUpgrade);
                GameEvents.ShowMessage(GameSession.LaserLevel == 1 ? "LÀSER DOBLE!" : "LÀSER HIPER!", 1.5f);
            }
            else
            {
                player.Stats.RestoreShield(shieldIfMaxed);
                AudioManager.Play(Sfx.ShieldRestore, 0.7f);
            }
        }
    }
}
