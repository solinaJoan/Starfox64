using UnityEngine;

namespace RailShooter.Core
{
    /// <summary>Tremolor de càmera additiu. Crida <see cref="Shake"/> des de qualsevol lloc.</summary>
    public class CameraShake : MonoBehaviour
    {
        private static CameraShake instance;
        private float trauma;

        [SerializeField] private float maxOffset = 0.6f;
        [SerializeField] private float maxAngle = 4f;
        [SerializeField] private float decay = 1.6f;

        public Vector3 Offset { get; private set; }
        public Quaternion Rotation { get; private set; } = Quaternion.identity;

        private void Awake() => instance = this;

        /// <summary>Afegeix tremolor (0..1). Valors acumulats es limiten a 1.</summary>
        public static void Shake(float amount)
        {
            if (instance != null)
                instance.trauma = Mathf.Clamp01(instance.trauma + amount);
        }

        private void LateUpdate()
        {
            trauma = Mathf.MoveTowards(trauma, 0f, decay * Time.deltaTime);
            float k = trauma * trauma;
            float t = Time.time * 25f;
            Offset = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * (2f * maxOffset * k);
            Rotation = Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(t, t) - 0.5f) * 2f * maxAngle * k);
        }
    }
}
