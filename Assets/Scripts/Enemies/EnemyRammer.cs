using RailShooter.Combat;
using RailShooter.Core;
using RailShooter.Player;
using UnityEngine;

namespace RailShooter.Enemies
{
    /// <summary>
    /// Dron kamikaze (comportament 3): sura quiet fins que la nau s'acosta, s'il·lumina uns
    /// instants per avisar i llavors s'hi llança a tota velocitat girant sobre si mateix.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class EnemyRammer : MonoBehaviour
    {
        private enum State { Idle, Warning, Charging }

        [SerializeField] private float triggerDistance = 110f;
        [SerializeField] private float warningTime = 0.6f;
        [SerializeField] private float chargeSpeed = 55f;
        [SerializeField] private float spinSpeed = 720f;
        [SerializeField] private Transform body;

        private State state;
        private float timer;
        private Vector3 direction;
        private Vector3 origin;
        private HitFlash flash;

        private void Awake()
        {
            origin = transform.position;
            flash = GetComponent<HitFlash>();
        }

        private void Update()
        {
            PlayerShip player = PlayerShip.Instance;
            float dt = Time.deltaTime;
            body.Rotate(0f, 0f, (state == State.Charging ? spinSpeed : 60f) * dt, Space.Self);

            switch (state)
            {
                case State.Idle:
                    transform.position = origin + Vector3.up * (Mathf.Sin(Time.time * 2f + origin.x) * 0.5f);
                    if (player != null && player.IsAlive && transform.position.z - player.transform.position.z < triggerDistance)
                    {
                        state = State.Warning;
                        timer = warningTime;
                    }
                    break;

                case State.Warning:
                    timer -= dt;
                    if (Mathf.Repeat(timer, 0.15f) < dt)
                        flash?.Flash(new Color(1f, 0.2f, 0.1f));
                    if (timer <= 0f)
                    {
                        state = State.Charging;
                        Vector3 target = player != null ? player.transform.position : transform.position + Vector3.back;
                        direction = (target - transform.position).normalized;
                        AudioManager.Play(Sfx.BombLaunch, 0.4f);
                    }
                    break;

                case State.Charging:
                    transform.position += direction * (chargeSpeed * dt);
                    break;
            }
        }
    }
}
