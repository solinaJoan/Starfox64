using RailShooter.Combat;
using RailShooter.Core;
using RailShooter.Player;
using UnityEngine;

namespace RailShooter.Enemies
{
    /// <summary>Canó reutilitzable pels enemics: dispara projectils cap a la nau amb una mica de predicció.</summary>
    public class EnemyGun : MonoBehaviour
    {
        [SerializeField] private Projectile boltPrefab;
        [SerializeField] private Transform muzzle;
        [Tooltip("Només dispara si la nau és com a mínim aquesta distància per darrere (Z)")]
        [SerializeField] private float minDistanceAhead = 12f;
        [SerializeField] private float maxRange = 220f;
        [SerializeField, Range(0f, 1f)] private float leadFactor = 0.7f;

        public Transform Muzzle => muzzle != null ? muzzle : transform;

        /// <summary>Cert si la nau és viva i en una posició on se li pot disparar de manera justa.</summary>
        public bool HasTarget(out PlayerShip player)
        {
            player = PlayerShip.Instance;
            if (player == null || !player.IsAlive)
                return false;
            float dz = Muzzle.position.z - player.transform.position.z;
            return dz > minDistanceAhead && dz < maxRange;
        }

        public Vector3 AimDirection(PlayerShip player)
        {
            Vector3 from = Muzzle.position;
            Vector3 target = player.transform.position;
            if (player.Rail != null)
            {
                float time = Vector3.Distance(from, target) / 60f;
                target += player.Rail.Velocity * (time * leadFactor);
            }
            return (target - from).normalized;
        }

        public void FireAt(PlayerShip player, float spreadDegrees = 0f)
        {
            Vector3 dir = AimDirection(player);
            if (spreadDegrees != 0f)
                dir = Quaternion.AngleAxis(spreadDegrees, Vector3.up) * dir;
            Fire(dir);
        }

        public void Fire(Vector3 direction)
        {
            if (boltPrefab == null)
                return;
            Projectile p = Instantiate(boltPrefab, Muzzle.position, Quaternion.LookRotation(direction));
            p.Launch(direction, Vector3.zero);
            AudioManager.Play(Sfx.EnemyLaser, 0.35f);
        }
    }
}
