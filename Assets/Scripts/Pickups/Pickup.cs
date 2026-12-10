using System.Collections;
using RailShooter.Combat;
using RailShooter.Core;
using RailShooter.Level;
using RailShooter.Player;
using UnityEngine;

namespace RailShooter.Pickups
{
    /// <summary>
    /// Base dels objectes recollibles: giren i suren; en recollir-los fan so, partícules
    /// i una petita animació abans de desaparèixer.
    /// </summary>
    public abstract class Pickup : MonoBehaviour, IPlayerContact
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Vector3 spin = new(0f, 90f, 0f);
        [SerializeField] private float bobAmplitude = 0.3f;
        [SerializeField] private GameObject collectFx;
        [SerializeField] private Sfx collectSound = Sfx.Pickup;
        [SerializeField] private float despawnBehind = 30f;

        private bool collected;
        private Vector3 visualOrigin;

        protected virtual void Awake()
        {
            if (visual == null)
                visual = transform;
            visualOrigin = visual.localPosition;
        }

        public void OnPlayerContact(PlayerShip player)
        {
            if (collected)
                return;
            collected = true;

            Apply(player);
            AudioManager.Play(collectSound);
            Fx.Spawn(collectFx, transform.position);
            foreach (Collider c in GetComponentsInChildren<Collider>())
                c.enabled = false;
            StartCoroutine(CollectAnimation(player.transform));
        }

        /// <summary>Efecte sobre el jugador.</summary>
        protected abstract void Apply(PlayerShip player);

        private void Update()
        {
            if (collected)
                return;
            visual.Rotate(spin * Time.deltaTime, Space.Self);
            visual.localPosition = visualOrigin + Vector3.up * (Mathf.Sin(Time.time * 3f) * bobAmplitude);

            RailController rail = RailController.Instance;
            if (rail != null && transform.position.z < rail.Z - despawnBehind)
                Destroy(gameObject);
        }

        // S'encongeix cap a la nau mentre gira ràpid
        private IEnumerator CollectAnimation(Transform target)
        {
            Vector3 startScale = transform.localScale;
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                float k = t / 0.25f;
                transform.position = Vector3.Lerp(transform.position, target.position, k);
                transform.localScale = startScale * (1f + 0.5f * Mathf.Sin(k * Mathf.PI)) * (1f - k);
                visual.Rotate(0f, 900f * Time.deltaTime, 0f, Space.Self);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
