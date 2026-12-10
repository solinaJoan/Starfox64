using UnityEngine;

namespace RailShooter.Level
{
    /// <summary>Destrueix l'objecte quan queda prou enrere de la càmera.</summary>
    public class DespawnBehindRail : MonoBehaviour
    {
        [SerializeField] private float distanceBehind = 40f;

        private void Update()
        {
            RailController rail = RailController.Instance;
            if (rail != null && transform.position.z < rail.Z - distanceBehind)
                Destroy(gameObject);
        }
    }
}
