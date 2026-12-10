using RailShooter.Core;
using UnityEngine;

namespace RailShooter.Combat
{
    /// <summary>Bomba del jugador: explota en impactar o en acabar el recorregut, i fa mal en àrea.</summary>
    public class Bomb : Projectile
    {
        [SerializeField] private float blastRadius = 30f;
        [SerializeField] private int blastDamage = 15;
        [SerializeField] private GameObject blastFx;

        private static readonly Collider[] Overlaps = new Collider[64];
        private bool exploded;

        protected override void OnImpact(Collider other, Vector3 point) => Explode();
        protected override void OnExpired() => Explode();

        private void Explode()
        {
            if (exploded)
                return;
            exploded = true;

            Vector3 center = transform.position;
            int n = Physics.OverlapSphereNonAlloc(center, blastRadius, Overlaps, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);

            // Un mateix objectiu pot tenir diversos colliders: el comptem una vegada
            var damaged = new System.Collections.Generic.HashSet<IDamageable>();
            for (int i = 0; i < n; i++)
            {
                IDamageable d = Overlaps[i].GetComponentInParent<IDamageable>();
                if (d != null && d.Team != team && d.IsAlive && damaged.Add(d))
                    d.TakeDamage(blastDamage, center);
            }

            // Les bombes també netegen els projectils enemics propers
            foreach (Projectile p in FindObjectsByType<Projectile>())
                if (p != this && p.Team != team && (p.transform.position - center).sqrMagnitude < blastRadius * blastRadius)
                    Destroy(p.gameObject);

            Fx.Spawn(blastFx, center);
            AudioManager.Play(Sfx.ExplosionLarge);
            CameraShake.Shake(0.5f);
            Destroy(gameObject);
        }
    }
}
