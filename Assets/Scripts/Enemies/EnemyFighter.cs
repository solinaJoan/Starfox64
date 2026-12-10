using RailShooter.Level;
using RailShooter.Player;
using UnityEngine;

namespace RailShooter.Enemies
{
    /// <summary>
    /// Caça enemic (comportament 1): arriba des de l'horitzó, es manté davant del jugador
    /// fent esses mentre dispara, i al cap d'una estona marxa cap amunt.
    /// </summary>
    [RequireComponent(typeof(EnemyGun))]
    public class EnemyFighter : MonoBehaviour
    {
        [SerializeField] private float keepAhead = 45f;
        [SerializeField] private float approachSharpness = 1.4f;
        [SerializeField] private Vector2 weaveAmplitude = new(5f, 2f);
        [SerializeField] private Vector2 weaveFrequency = new(0.9f, 1.4f);
        [SerializeField] private float stayTime = 9f;
        [SerializeField] private float fireInterval = 1.8f;
        [SerializeField] private float bankAngle = 40f;

        private EnemyGun gun;
        private Vector2 offset;
        private float phase;
        private float age;
        private float nextShot;
        private Vector3 lastPos;

        private void Awake()
        {
            gun = GetComponent<EnemyGun>();
            lastPos = transform.position;
        }

        /// <summary>Posició dins la formació (relativa al raïl) i desfasament del moviment.</summary>
        public void Configure(Vector2 formationOffset, float weavePhase)
        {
            offset = formationOffset;
            phase = weavePhase * Mathf.PI * 2f;
            nextShot = 2f + weavePhase * fireInterval;
        }

        private void Update()
        {
            RailController rail = RailController.Instance;
            if (rail == null)
                return;

            float dt = Time.deltaTime;
            age += dt;

            float t = age + phase;
            Vector3 anchor = rail.transform.position + new Vector3(
                offset.x + Mathf.Sin(t * weaveFrequency.x) * weaveAmplitude.x,
                offset.y + Mathf.Cos(t * weaveFrequency.y) * weaveAmplitude.y,
                keepAhead);

            bool leaving = age > stayTime;
            if (leaving)
                anchor += new Vector3(offset.x * 3f, 25f, 40f) * (age - stayTime);

            transform.position = Vector3.Lerp(transform.position, anchor, 1f - Mathf.Exp(-approachSharpness * dt));

            // Mira cap al jugador i s'inclina segons el moviment lateral
            float lateral = (transform.position.x - lastPos.x) / Mathf.Max(dt, 1e-4f);
            lastPos = transform.position;
            float bank = Mathf.Clamp(-lateral * 6f, -bankAngle, bankAngle);
            PlayerShip player = PlayerShip.Instance;
            Vector3 look = player != null && !leaving ? player.transform.position - transform.position : Vector3.forward;
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(look) * Quaternion.Euler(0f, 0f, bank),
                1f - Mathf.Exp(-5f * dt));

            if (!leaving && age >= nextShot && gun.HasTarget(out PlayerShip target))
            {
                nextShot = age + fireInterval;
                gun.FireAt(target);
            }

            if (age > stayTime + 4f)
                Destroy(gameObject);
        }
    }
}
