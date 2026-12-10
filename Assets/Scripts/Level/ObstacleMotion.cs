using UnityEngine;

namespace RailShooter.Level
{
    /// <summary>Moviments simples per a obstacles: rotació contínua i/o oscil·lació.</summary>
    public class ObstacleMotion : MonoBehaviour
    {
        [Header("Rotació")]
        public Vector3 rotationAxis = Vector3.forward;
        public float rotationSpeed;

        [Header("Oscil·lació")]
        public Vector3 oscillationAxis = Vector3.right;
        public float amplitude;
        public float period = 3f;
        public float phase;

        private Vector3 origin;

        private void Start() => origin = transform.localPosition;

        private void Update()
        {
            if (rotationSpeed != 0f)
                transform.Rotate(rotationAxis, rotationSpeed * Time.deltaTime, Space.Self);

            if (amplitude != 0f && period > 0f)
            {
                float s = Mathf.Sin((Time.time / period + phase) * Mathf.PI * 2f);
                transform.localPosition = origin + oscillationAxis * (s * amplitude);
            }
        }
    }
}
