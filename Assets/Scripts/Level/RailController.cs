using UnityEngine;

namespace RailShooter.Level
{
    /// <summary>
    /// El "raïl": un punt que avança en línia recta per l'eix Z a velocitat constant.
    /// La nau i la càmera en són fills, de manera que el jugador només es mou en X i Y.
    /// </summary>
    public class RailController : MonoBehaviour
    {
        [SerializeField] private float speed = 30f;

        public static RailController Instance { get; private set; }

        /// <summary>Velocitat d'avanç. Es pot canviar en temps d'execució (p. ex. per frenar als crèdits).</summary>
        public float Speed
        {
            get => speed;
            set => speed = Mathf.Max(0f, value);
        }
        public float Z => transform.position.z;
        public Vector3 Velocity => Vector3.forward * speed;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void PlaceAt(float z) => transform.position = new Vector3(0f, 0f, z);

        private void Update() => transform.position += Velocity * Time.deltaTime;
    }
}
