using RailShooter.Core;
using UnityEngine;

namespace RailShooter.Combat
{
    /// <summary>
    /// Projectil que es desplaça en línia recta. Fa un "sweep" amb SphereCast cada frame per
    /// no travessar objectes a gran velocitat. Ignora els triggers que no són objectius vàlids.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] protected float speed = 150f;
        [SerializeField] protected float lifetime = 1.5f;
        [SerializeField] protected float radius = 0.25f;
        [SerializeField] protected int damage = 1;
        [SerializeField] protected Team team = Team.Player;
        [SerializeField] protected GameObject impactFx;
        [SerializeField] protected Sfx impactSound = Sfx.Hit;

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        protected Vector3 velocity;
        private float age;

        public Team Team => team;

        /// <summary>Dispara cap a <paramref name="direction"/>; <paramref name="inherited"/> és la velocitat del tirador.</summary>
        public void Launch(Vector3 direction, Vector3 inherited, int damageOverride = -1)
        {
            velocity = direction.normalized * speed + inherited;
            transform.rotation = Quaternion.LookRotation(velocity);
            if (damageOverride > 0)
                damage = damageOverride;
        }

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age > lifetime)
            {
                OnExpired();
                return;
            }

            Vector3 step = velocity * dt;
            if (Sweep(step, out RaycastHit hit))
            {
                transform.position = hit.point;
                OnImpact(hit.collider, hit.point);
                return;
            }
            transform.position += step;
        }

        private bool Sweep(Vector3 step, out RaycastHit best)
        {
            best = default;
            float dist = step.magnitude;
            if (dist <= 0f)
                return false;

            int n = Physics.SphereCastNonAlloc(transform.position, radius, step / dist, Hits, dist,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

            float bestDist = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = Hits[i];
                if (h.distance >= bestDist || !IsValidTarget(h.collider))
                    continue;
                bestDist = h.distance;
                best = h;
                found = true;
            }
            // SphereCast retorna point = zero quan comença dins del collider
            if (found && best.point == Vector3.zero && best.distance == 0f)
                best.point = transform.position;
            return found;
        }

        private bool IsValidTarget(Collider c)
        {
            IDamageable d = c.GetComponentInParent<IDamageable>();
            if (d != null)
                return d.Team != team && d.IsAlive;
            // Sense vida: els triggers (pickups, checkpoints) no aturen projectils; la geometria sòlida sí
            return !c.isTrigger;
        }

        protected virtual void OnImpact(Collider other, Vector3 point)
        {
            other.GetComponentInParent<IDamageable>()?.TakeDamage(damage, point);
            Fx.Spawn(impactFx, point);
            AudioManager.Play(impactSound, 0.6f);
            Destroy(gameObject);
        }

        protected virtual void OnExpired() => Destroy(gameObject);
    }
}
