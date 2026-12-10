using System;
using System.Collections;
using RailShooter.Combat;
using RailShooter.Core;
using RailShooter.Level;
using RailShooter.Player;
using UnityEngine;

namespace RailShooter.Enemies
{
    /// <summary>
    /// Boss final. Es manté davant del jugador mentre el raïl avança.
    /// Fase 1: els dos braços disparen ventalls; el nucli està blindat.
    /// Fase 2: destruïts els braços, el nucli queda exposat, es mou més ràpid i dispara anells i ràfegues.
    /// </summary>
    public class BossController : MonoBehaviour
    {
        [Header("Parts")]
        [SerializeField] private Health core;
        [SerializeField] private Health[] arms = Array.Empty<Health>();
        [SerializeField] private EnemyGun coreGun;
        [SerializeField] private Transform coreShield;

        [Header("Moviment")]
        [SerializeField] private float distanceAhead = 60f;
        [SerializeField] private float entryDistance = 300f;
        [SerializeField] private Vector2 sway = new(7f, 3f);
        [SerializeField] private float baseHeight = 7f;

        [Header("Atacs")]
        [SerializeField] private float armFireInterval = 2.2f;
        [SerializeField] private float coreFireInterval = 1.4f;
        [SerializeField] private float ringInterval = 4f;
        [SerializeField] private int ringBolts = 14;

        [Header("Mort")]
        [SerializeField] private GameObject explosionFx;
        [SerializeField] private GameObject finalExplosionFx;

        public event Action<float> HealthChanged; // 0..1

        /// <summary>Vida conjunta de totes les parts (0..1). Les parts destruïdes compten com a 0.</summary>
        public float HealthFraction
        {
            get
            {
                int cur = core != null ? core.Current : 0;
                foreach (Health a in arms)
                    cur += a != null ? a.Current : 0;
                return totalMaxHealth > 0 ? (float)cur / totalMaxHealth : 0f;
            }
        }

        private int totalMaxHealth;
        private float age;
        private float entry;
        private float nextArmShot = 2.5f;
        private float nextCoreShot;
        private float nextRing;
        private bool phaseTwo;
        private bool dying;

        private void Start()
        {
            totalMaxHealth = core.Max;
            foreach (Health a in arms)
                totalMaxHealth += a.Max;

            core.Invulnerable = true;
            core.Damaged += OnPartDamaged;
            core.Died += OnCoreDestroyed;
            foreach (Health a in arms)
            {
                a.Damaged += OnPartDamaged;
                a.Died += OnArmDestroyed;
            }

            entry = entryDistance;
            AudioManager.Play(Sfx.BossAlarm);
            GameEvents.ShowMessage("<color=#FF5544>ALERTA!</color>\nNUCLI ENEMIC DETECTAT", 3f);
            GameEvents.RaiseBossSpawned(this);
        }

        private void Update()
        {
            RailController rail = RailController.Instance;
            if (rail == null || dying)
                return;

            float dt = Time.deltaTime;
            age += dt;
            entry = Mathf.MoveTowards(entry, 0f, 60f * dt);

            float speed = phaseTwo ? 1.7f : 1f;
            Vector3 target = rail.transform.position + new Vector3(
                Mathf.Sin(age * 0.5f * speed) * sway.x,
                baseHeight + Mathf.Sin(age * 0.9f * speed) * sway.y,
                distanceAhead + entry);
            transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-3f * dt));

            PlayerShip player = PlayerShip.Instance;
            if (player != null)
            {
                Quaternion look = Quaternion.LookRotation(player.transform.position - transform.position);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-1.5f * dt));
            }

            if (entry > 1f)
                return; // encara està entrant: no ataca

            if (!phaseTwo)
                ArmAttacks();
            else
                CoreAttacks();
        }

        private void ArmAttacks()
        {
            if (age < nextArmShot)
                return;
            nextArmShot = age + armFireInterval;

            foreach (Health arm in arms)
            {
                if (arm == null || !arm.IsAlive || !arm.TryGetComponent(out EnemyGun gun) || !gun.HasTarget(out PlayerShip p))
                    continue;
                for (int i = -1; i <= 1; i++)
                    gun.FireAt(p, i * 8f);
            }
        }

        private void CoreAttacks()
        {
            if (coreGun.HasTarget(out PlayerShip p) && age >= nextCoreShot)
            {
                nextCoreShot = age + coreFireInterval;
                StartCoroutine(Burst(p));
            }

            if (age >= nextRing)
            {
                nextRing = age + ringInterval;
                Vector3 forward = (p != null ? p.transform.position - coreGun.Muzzle.position : -transform.forward).normalized;
                Vector3 side = Vector3.Cross(forward, Vector3.up).normalized;
                for (int i = 0; i < ringBolts; i++)
                {
                    float a = i * Mathf.PI * 2f / ringBolts;
                    Vector3 spread = (side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * 0.22f;
                    coreGun.Fire((forward + spread).normalized);
                }
            }
        }

        private IEnumerator Burst(PlayerShip p)
        {
            for (int i = 0; i < 4 && p != null && p.IsAlive && !dying; i++)
            {
                coreGun.FireAt(p);
                yield return new WaitForSeconds(0.12f);
            }
        }

        private void OnPartDamaged(Health _) => HealthChanged?.Invoke(HealthFraction);

        private void OnArmDestroyed(Health _)
        {
            CameraShake.Shake(0.5f);
            HealthChanged?.Invoke(HealthFraction);
            foreach (Health a in arms)
                if (a != null && a.IsAlive)
                    return;

            // Tots els braços destruïts: el nucli queda exposat
            phaseTwo = true;
            core.Invulnerable = false;
            nextRing = age + 1.5f;
            if (coreShield != null)
                coreShield.gameObject.SetActive(false);
            GameEvents.ShowMessage("EL NUCLI ÉS VULNERABLE!", 2f);
        }

        private void OnCoreDestroyed(Health _)
        {
            HealthChanged?.Invoke(0f);
            StartCoroutine(DeathSequence());
        }

        private IEnumerator DeathSequence()
        {
            dying = true;
            if (PlayerShip.Instance != null)
                PlayerShip.Instance.Invincible = true;
            foreach (Projectile p in FindObjectsByType<Projectile>())
                if (p.Team == Team.Enemy)
                    Destroy(p.gameObject);

            RailController rail = RailController.Instance;
            for (int i = 0; i < 10; i++)
            {
                if (rail != null)
                    transform.position += rail.Velocity * 0.22f; // continua al davant mentre explota
                Fx.Spawn(explosionFx, transform.position + UnityEngine.Random.insideUnitSphere * 6f, 1.5f);
                AudioManager.Play(Sfx.ExplosionSmall);
                CameraShake.Shake(0.25f);
                transform.Rotate(UnityEngine.Random.insideUnitSphere * 8f);
                yield return new WaitForSeconds(0.22f);
            }

            Fx.Spawn(finalExplosionFx, transform.position, 4f);
            AudioManager.Play(Sfx.ExplosionLarge);
            CameraShake.Shake(1f);
            GameEvents.RaiseBossDefeated();
            Destroy(gameObject);
        }
    }
}
