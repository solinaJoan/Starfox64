using RailShooter.Core;
using RailShooter.Player;
using UnityEngine;

namespace RailShooter.Pickups
{
    /// <summary>"Supply Ring": restaura part de l'escut.</summary>
    public class SupplyRing : Pickup
    {
        [SerializeField] private int shieldAmount = 40;

        protected override void Apply(PlayerShip player)
        {
            player.Stats.RestoreShield(shieldAmount);
            AudioManager.Play(Sfx.ShieldRestore, 0.7f);
        }
    }
}
