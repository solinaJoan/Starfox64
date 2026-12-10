using RailShooter.Combat;
using RailShooter.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RailShooter.Player
{
    /// <summary>
    /// Armes del jugador: làser amb el botó esquerre (mantenir per ràfega) i bombes amb el dret.
    /// El nivell del làser (<see cref="GameSession.LaserLevel"/>) decideix quants canons i quin projectil.
    /// </summary>
    [RequireComponent(typeof(PlayerShip))]
    public class PlayerWeapons : MonoBehaviour
    {
        [Header("Làser")]
        [SerializeField] private Projectile laserPrefab;
        [SerializeField] private Projectile upgradedLaserPrefab;
        [SerializeField] private float fireRate = 7f;
        [Tooltip("Posició dels canons respecte el centre del model (en metres, no s'escala)")]
        [SerializeField] private Vector3 centerMuzzle = new(0f, 0f, 0.8f);
        [SerializeField] private Vector3 wingMuzzle = new(0.45f, 0f, 0.3f);

        [Header("Bombes")]
        [SerializeField] private Bomb bombPrefab;
        [SerializeField] private float bombCooldown = 0.6f;

        private PlayerShip ship;
        private float nextShot;
        private float nextBomb;

        private void Awake() => ship = GetComponent<PlayerShip>();

        private void Update()
        {
            if (!ship.IsAlive || ship.Invincible || Time.timeScale == 0f || Mouse.current == null)
                return;

            if (Mouse.current.leftButton.isPressed && Time.time >= nextShot)
            {
                nextShot = Time.time + 1f / fireRate;
                FireLaser();
            }

            if (Mouse.current.rightButton.wasPressedThisFrame && Time.time >= nextBomb)
            {
                nextBomb = Time.time + bombCooldown;
                FireBomb();
            }
        }

        private void FireLaser()
        {
            int level = GameSession.LaserLevel;
            Projectile prefab = level >= 2 && upgradedLaserPrefab != null ? upgradedLaserPrefab : laserPrefab;

            if (level == 0)
            {
                Spawn(prefab, centerMuzzle);
            }
            else
            {
                Spawn(prefab, wingMuzzle);
                Spawn(prefab, new Vector3(-wingMuzzle.x, wingMuzzle.y, wingMuzzle.z));
            }
            AudioManager.Play(Sfx.PlayerLaser, 0.5f);
        }

        private void FireBomb()
        {
            if (!ship.Stats.UseBomb())
            {
                AudioManager.Play(Sfx.UiSelect, 0.5f); // "clic" buit: no queden bombes
                return;
            }
            Spawn(bombPrefab, centerMuzzle);
            AudioManager.Play(Sfx.BombLaunch);
        }

        private void Spawn(Projectile prefab, Vector3 localOffset)
        {
            Transform model = ship.Model;
            Vector3 pos = model.position + model.rotation * localOffset;
            Vector3 dir = (ship.AimPoint - pos).normalized;
            Projectile p = Instantiate(prefab, pos, Quaternion.LookRotation(dir));
            p.Launch(dir, ship.Rail != null ? ship.Rail.Velocity : Vector3.zero);
        }
    }
}
