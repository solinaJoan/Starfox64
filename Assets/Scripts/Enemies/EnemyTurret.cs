using RailShooter.Player;
using UnityEngine;

namespace RailShooter.Enemies
{
    /// <summary>
    /// Torreta fixa (comportament 2): està quieta al terra o sobre un edifici, gira el canó
    /// cap a la nau quan s'hi acosta i dispara ràfegues.
    /// </summary>
    [RequireComponent(typeof(EnemyGun))]
    public class EnemyTurret : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private float turnSpeed = 4f;
        [SerializeField] private float burstInterval = 2.2f;
        [SerializeField] private int burstCount = 3;
        [SerializeField] private float burstSpacing = 0.15f;

        private EnemyGun gun;
        private float nextBurst = 0.8f;
        private int shotsLeft;
        private float nextShot;
        private float age;

        private void Awake() => gun = GetComponent<EnemyGun>();

        private void Update()
        {
            age += Time.deltaTime;
            if (!gun.HasTarget(out PlayerShip player))
                return;

            Vector3 dir = gun.AimDirection(player);
            head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));

            if (shotsLeft == 0 && age >= nextBurst)
            {
                shotsLeft = burstCount;
                nextBurst = age + burstInterval;
            }
            if (shotsLeft > 0 && age >= nextShot)
            {
                shotsLeft--;
                nextShot = age + burstSpacing;
                gun.Fire(gun.Muzzle.forward);
            }
        }
    }
}
