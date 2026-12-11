using RailShooter.Combat;
using RailShooter.Core;
using UnityEngine;

namespace RailShooter.Credits
{
    /// <summary>
    /// Lletra o personatge dels crèdits que es pot disparar: parpelleja en rebre un impacte
    /// i esclata quan se li acaba la vida.
    /// </summary>
    public class CreditTarget : MonoBehaviour, IDamageable
    {
        [SerializeField] private int health = 2;
        [SerializeField] private GameObject explosionFx;
        [SerializeField] private float explosionScale = 1f;

        private HitFlash flash;

        public Team Team => Team.Enemy;
        public bool IsAlive => health > 0;

        /// <summary>Converteix un objecte ja creat (amb els seus renderers i colliders) en objectiu.</summary>
        public static CreditTarget Setup(GameObject go, int health, GameObject explosionFx, float explosionScale)
        {
            CreditTarget target = go.AddComponent<CreditTarget>();
            target.health = Mathf.Max(1, health);
            target.explosionFx = explosionFx;
            target.explosionScale = explosionScale;
            target.flash = go.AddComponent<HitFlash>();
            return target;
        }

        public void TakeDamage(int amount, Vector3 hitPoint)
        {
            if (!IsAlive || amount <= 0)
                return;

            health -= amount;
            if (health > 0)
            {
                flash.Flash(Color.white);
                return;
            }

            Fx.Spawn(explosionFx, VisualCenter(), explosionScale);
            AudioManager.Play(Sfx.ExplosionSmall);
            CameraShake.Shake(0.1f);
            Destroy(gameObject);
        }

        private Vector3 VisualCenter()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return transform.position;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers)
                b.Encapsulate(r.bounds);
            return b.center;
        }
    }
}
