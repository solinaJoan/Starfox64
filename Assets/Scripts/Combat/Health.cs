using System;
using RailShooter.Core;
using UnityEngine;

namespace RailShooter.Combat
{
    /// <summary>
    /// Vida d'un enemic o objecte destructible: flaix en rebre mal, explosió, so i objecte deixat en morir.
    /// </summary>
    public class Health : MonoBehaviour, IDamageable
    {
        private const float MinDropHeight = 3f;

        [SerializeField] private int maxHealth = 3;
        [SerializeField] private Team team = Team.Enemy;
        [SerializeField] private bool invulnerable;

        [Header("Mort")]
        [SerializeField] private GameObject explosionFx;
        [SerializeField] private float explosionScale = 1f;
        [SerializeField] private Sfx deathSound = Sfx.ExplosionSmall;
        [SerializeField] private float shakeOnDeath = 0.15f;
        [SerializeField] private bool destroyOnDeath = true;

        [Header("Objecte que deixa")]
        [SerializeField] private GameObject dropPrefab;
        [SerializeField, Range(0f, 1f)] private float dropChance;

        public event Action<Health> Damaged;
        public event Action<Health> Died;

        public Team Team => team;
        public bool IsAlive => Current > 0;
        public int Current { get; private set; }
        public int Max => maxHealth;
        public bool Invulnerable { get => invulnerable; set => invulnerable = value; }

        private HitFlash flash;

        private void Awake()
        {
            Current = maxHealth;
            flash = GetComponent<HitFlash>();
        }

        public void SetDrop(GameObject prefab, float chance)
        {
            dropPrefab = prefab;
            dropChance = chance;
        }

        public void TakeDamage(int amount, Vector3 hitPoint)
        {
            if (!IsAlive || amount <= 0)
                return;

            if (invulnerable)
            {
                flash?.Flash(new Color(0.4f, 0.6f, 1f)); // "rebota": no fa mal
                return;
            }

            Current = Mathf.Max(0, Current - amount);
            flash?.Flash(Color.white);
            Damaged?.Invoke(this);

            if (Current == 0)
                Die();
        }

        public void Kill()
        {
            if (!IsAlive)
                return;
            Current = 0;
            Die();
        }

        private void Die()
        {
            Fx.Spawn(explosionFx, transform.position, explosionScale);
            AudioManager.Play(deathSound);
            CameraShake.Shake(shakeOnDeath);

            if (dropPrefab != null && UnityEngine.Random.value < dropChance)
            {
                // Sempre a una alçada on la nau el pugui agafar
                Vector3 pos = transform.position;
                pos.y = Mathf.Max(pos.y, MinDropHeight);
                Instantiate(dropPrefab, pos, Quaternion.identity);
            }

            Died?.Invoke(this);

            if (destroyOnDeath)
                Destroy(gameObject);
        }
    }
}
