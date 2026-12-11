using System.Collections;
using RailShooter.Combat;
using RailShooter.Core;
using UnityEngine;

namespace RailShooter.Enemies
{
    /// <summary>
    /// Escut d'energia que envolta la nau central del boss mentre les dues naves laterals siguin vives.
    /// - Bloqueja els projectils (té collider i implementa IDamageable, però no rep mal).
    /// - Batega suaument i el patró d'hexàgons es desplaça.
    /// - S'il·lumina quan rep un impacte, perquè el jugador vegi que està protegit.
    /// - Quan moren els braços, parpelleja, s'infla i s'esvaeix amb guspires i so.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class BossShield : MonoBehaviour, IDamageable
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");

        [SerializeField] private Health[] arms = System.Array.Empty<Health>();
        [SerializeField] private Color color = new(1f, 0.16f, 0.1f, 0.8f);
        [SerializeField] private Vector2 tiling = new(4f, 3f);
        [SerializeField] private Vector2 scrollSpeed = new(0.04f, 0.02f);

        [Header("Batec i impacte")]
        [SerializeField] private float pulseSpeed = 2.5f;
        [SerializeField] private float pulseAmount = 0.25f;
        [SerializeField] private float hitBoost = 1.6f;
        [SerializeField] private float hitDecay = 6f;

        [Header("Caiguda de l'escut")]
        [SerializeField] private float flickerTime = 0.45f;
        [SerializeField] private float fadeTime = 0.5f;
        [SerializeField] private float growOnFade = 0.35f;
        [SerializeField] private GameObject collapseFx;

        public Team Team => Team.Enemy;
        public bool IsAlive => !collapsing;

        private Renderer rend;
        private Collider col;
        private MaterialPropertyBlock block;
        private Vector3 baseScale;
        private float hit;
        private float fade = 1f;
        private bool collapsing;

        private void Awake()
        {
            rend = GetComponent<Renderer>();
            col = GetComponent<Collider>();
            block = new MaterialPropertyBlock();
            baseScale = transform.localScale;
        }

        private void Start()
        {
            foreach (Health a in arms)
                if (a != null)
                    a.Died += OnArmDied;
        }

        private void OnDestroy()
        {
            foreach (Health a in arms)
                if (a != null)
                    a.Died -= OnArmDied;
        }

        private void Update()
        {
            hit = Mathf.MoveTowards(hit, 0f, hitDecay * Time.deltaTime);
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            float intensity = (pulse + hit * hitBoost) * fade;

            Color c = color * intensity;
            c.a = Mathf.Clamp01(color.a * intensity);
            Vector2 offset = scrollSpeed * Time.time;

            rend.GetPropertyBlock(block);
            block.SetColor(BaseColor, c);
            block.SetVector(BaseMapST, new Vector4(tiling.x, tiling.y, offset.x, offset.y));
            rend.SetPropertyBlock(block);
        }

        /// <summary>Un impacte no fa mal: només il·lumina l'escut (el so l'ha posat el projectil).</summary>
        public void TakeDamage(int amount, Vector3 hitPoint)
        {
            if (!collapsing)
                hit = 1f;
        }

        private void OnArmDied(Health _)
        {
            foreach (Health a in arms)
                if (a != null && a.IsAlive)
                    return;
            if (!collapsing)
                StartCoroutine(Collapse());
        }

        private IEnumerator Collapse()
        {
            collapsing = true;
            if (col != null)
                col.enabled = false; // a partir d'ara els trets arriben a la nau central

            // 1) Parpelleig: l'escut falla
            for (float t = 0f; t < flickerTime; t += 0.06f)
            {
                rend.enabled = !rend.enabled;
                hit = 1f;
                yield return new WaitForSeconds(0.06f);
            }
            rend.enabled = true;

            // 2) Esclat: guspires, so i una petita sacsejada
            Fx.Spawn(collapseFx, transform.position, 2.5f);
            AudioManager.Play(Sfx.ExplosionSmall);
            CameraShake.Shake(0.3f);

            // 3) S'infla i s'esvaeix
            for (float t = 0f; t < fadeTime; t += Time.deltaTime)
            {
                float k = t / fadeTime;
                fade = 1f - k;
                hit = 1f - k;
                transform.localScale = baseScale * (1f + growOnFade * k);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
