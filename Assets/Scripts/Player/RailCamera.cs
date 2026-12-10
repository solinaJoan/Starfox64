using RailShooter.Core;
using UnityEngine;

namespace RailShooter.Player
{
    /// <summary>
    /// Càmera en tercera persona, filla del raïl. Segueix la nau parcialment (amb retard)
    /// perquè el jugador vegi el marge de moviment que té, com als rail shooters clàssics.
    /// </summary>
    [RequireComponent(typeof(CameraShake))]
    public class RailCamera : MonoBehaviour
    {
        [SerializeField] private Transform ship;
        [SerializeField] private Vector3 baseOffset = new(0f, 2.6f, -8.5f);
        [SerializeField] private float follow = 0.7f;
        [SerializeField] private float lookFollow = 0.35f;
        [SerializeField] private float lookAhead = 25f;
        [SerializeField] private float smoothing = 6f;
        [SerializeField] private float tiltPerUnit = 0.35f;
        [Tooltip("La càmera no baixa mai per sota d'aquesta altura (no es veu el cel per sota del terra)")]
        [SerializeField] private float minHeight = 1f;

        private CameraShake shake;
        private Vector3 smoothedTarget;
        private Vector3 lastShipPos;
        private float smoothedLateral;

        private void Awake()
        {
            shake = GetComponent<CameraShake>();
            smoothedTarget = ship.localPosition;
            lastShipPos = ship.localPosition;
        }

        private void LateUpdate()
        {
            Vector3 shipPos = ship.localPosition;
            smoothedTarget = Vector3.Lerp(smoothedTarget, shipPos, 1f - Mathf.Exp(-smoothing * Time.deltaTime));

            Vector3 camPos = baseOffset + new Vector3(smoothedTarget.x * follow, smoothedTarget.y * follow, 0f);
            camPos.y = Mathf.Max(camPos.y, minHeight);
            Vector3 look = new Vector3(smoothedTarget.x * lookFollow, smoothedTarget.y * lookFollow + 1f, lookAhead);

            float lateral = Time.deltaTime > 0f ? (shipPos.x - lastShipPos.x) / Time.deltaTime : 0f;
            lastShipPos = shipPos;
            smoothedLateral = Mathf.Lerp(smoothedLateral, lateral, 1f - Mathf.Exp(-4f * Time.deltaTime));

            transform.localPosition = camPos + shake.Offset;
            transform.localRotation = Quaternion.LookRotation(look - camPos)
                                      * Quaternion.Euler(0f, 0f, -smoothedLateral * tiltPerUnit)
                                      * shake.Rotation;
        }
    }
}
