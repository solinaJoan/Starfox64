using UnityEngine;

namespace RailShooter.Combat
{
    /// <summary>Fa parpellejar els renderers d'un objecte d'un color quan rep un impacte.</summary>
    public class HitFlash : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private float duration = 0.08f;

        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private float timer;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        public void Flash(Color color)
        {
            timer = duration;
            block.SetColor(BaseColor, color);
            block.SetColor(EmissionColor, color * 2f);
            foreach (Renderer r in renderers)
                if (r != null && r is not ParticleSystemRenderer && r is not TrailRenderer)
                    r.SetPropertyBlock(block);
            enabled = true;
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f)
                return;

            foreach (Renderer r in renderers)
                if (r != null && r is not ParticleSystemRenderer && r is not TrailRenderer)
                    r.SetPropertyBlock(null);
            enabled = false;
        }
    }
}
