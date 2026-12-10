using UnityEngine;

namespace RailShooter.Combat
{
    /// <summary>Fa mal a la nau quan hi xoca (edificis, obstacles, enemics).</summary>
    public class ContactDamage : MonoBehaviour, IPlayerContact
    {
        [SerializeField] private int damage = 20;
        [Tooltip("Si té Health, es destrueix en xocar (p. ex. un dron kamikaze)")]
        [SerializeField] private bool dieOnContact;

        public void OnPlayerContact(Player.PlayerShip player)
        {
            if (!player.TakeHit(damage, player.transform.position))
                return;

            if (dieOnContact && TryGetComponent(out Health health))
                health.Kill();
        }
    }
}
