using System.Collections;
using RailShooter.Combat;
using RailShooter.Core;
using RailShooter.Level;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RailShooter.Player
{
    /// <summary>
    /// Nau del jugador. Es mou en el pla XY del raïl (WASD), el model apunta cap al ratolí,
    /// s'inclina en girar i fa el "barrel roll" (Q/E), que la fa invulnerable durant la maniobra.
    /// Ha de ser filla del <see cref="RailController"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerShip : MonoBehaviour, IDamageable
    {
        [Header("Referències")]
        [SerializeField] private Transform model;
        [SerializeField] private TrailRenderer[] rollTrails;

        [Header("Moviment (espai local del raïl)")]
        [SerializeField] private Vector2 boundsX = new(-9f, 9f);
        [SerializeField] private Vector2 boundsY = new(1.5f, 11f);
        [SerializeField] private float moveSpeed = 14f;
        [SerializeField] private float acceleration = 70f;

        [Header("Apuntar")]
        [SerializeField] private float aimDistance = 60f;
        [SerializeField] private float maxAimAngle = 35f;
        [SerializeField] private float aimSmoothing = 14f;
        [SerializeField] private float bankAngle = 35f;

        [Header("Barrel roll")]
        [SerializeField] private float rollDuration = 0.5f;
        [SerializeField] private float rollCooldown = 0.35f;
        [SerializeField] private float rollSpeedBoost = 1.8f;

        [Header("Efectes")]
        [SerializeField] private GameObject hitFx;
        [SerializeField] private GameObject smallExplosionFx;
        [SerializeField] private GameObject deathFx;
        [Tooltip("Altura del terra on s'estavella la nau en morir (no el travessa)")]
        [SerializeField] private float crashHeight = 0.4f;

        public static PlayerShip Instance { get; private set; }

        public PlayerStats Stats { get; private set; }
        public RailController Rail { get; private set; }
        public Transform Model => model;
        public bool IsAlive => !Stats.IsDead;
        public bool IsRolling => rollTimer > 0f;
        /// <summary>Si és cert, no rep mal (p. ex. un cop derrotat el boss).</summary>
        public bool Invincible { get; set; }
        public Team Team => Team.Player;
        public Vector3 AimPoint { get; private set; }

        private InputAction moveAction;
        private InputAction rollLeftAction;
        private InputAction rollRightAction;
        private Camera cam;
        private Renderer[] modelRenderers;
        private Vector2 position;
        private Vector2 velocity;
        private Quaternion aimRotation = Quaternion.identity;
        private float rollTimer;
        private float rollCooldownTimer;
        private float rollSign;
        private bool controlEnabled = true;

        private void Awake()
        {
            Instance = this;
            Stats = GetComponent<PlayerStats>();
            Rail = GetComponentInParent<RailController>();
            modelRenderers = model.GetComponentsInChildren<Renderer>();
            position = transform.localPosition;

            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            rollLeftAction = new InputAction("RollLeft", binding: "<Keyboard>/q");
            rollRightAction = new InputAction("RollRight", binding: "<Keyboard>/e");

            SetTrails(false);
        }

        private void OnEnable()
        {
            moveAction.Enable();
            rollLeftAction.Enable();
            rollRightAction.Enable();
            Stats.Died += OnDied;
        }

        private void OnDisable()
        {
            moveAction.Disable();
            rollLeftAction.Disable();
            rollRightAction.Disable();
            Stats.Died -= OnDied;
        }

        private void OnDestroy()
        {
            moveAction.Dispose();
            rollLeftAction.Dispose();
            rollRightAction.Dispose();
            if (Instance == this)
                Instance = null;
        }

        private void Start() => cam = Camera.main;

        private void Update()
        {
            if (!controlEnabled || Time.timeScale == 0f)
                return;

            float dt = Time.deltaTime;
            UpdateMovement(dt);
            UpdateRoll(dt);
            UpdateModelRotation(dt);
            UpdateInvulnerabilityBlink();
        }

        // ───────────────────────── Moviment ─────────────────────────

        private void UpdateMovement(float dt)
        {
            Vector2 input = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            float speed = moveSpeed * (IsRolling ? rollSpeedBoost : 1f);
            velocity = Vector2.MoveTowards(velocity, input * speed, acceleration * dt);
            position += velocity * dt;

            if (position.x < boundsX.x || position.x > boundsX.y) velocity.x = 0f;
            if (position.y < boundsY.x || position.y > boundsY.y) velocity.y = 0f;
            position.x = Mathf.Clamp(position.x, boundsX.x, boundsX.y);
            position.y = Mathf.Clamp(position.y, boundsY.x, boundsY.y);

            transform.localPosition = new Vector3(position.x, position.y, 0f);
        }

        private void UpdateRoll(float dt)
        {
            rollCooldownTimer -= dt;
            if (rollTimer > 0f)
            {
                rollTimer -= dt;
                if (rollTimer <= 0f)
                    SetTrails(false);
                return;
            }

            if (rollCooldownTimer > 0f)
                return;
            if (rollLeftAction.WasPressedThisFrame())
                StartRoll(1f);
            else if (rollRightAction.WasPressedThisFrame())
                StartRoll(-1f);
        }

        private void StartRoll(float sign)
        {
            rollSign = sign;
            rollTimer = rollDuration;
            rollCooldownTimer = rollDuration + rollCooldown;
            velocity.x += -sign * moveSpeed; // empenta lateral en la direcció del gir
            SetTrails(true);
            AudioManager.Play(Sfx.BarrelRoll);
        }

        private void SetTrails(bool on)
        {
            foreach (TrailRenderer t in rollTrails)
                if (t != null)
                    t.emitting = on;
        }

        // ───────────────────────── Orientació ─────────────────────────

        private void UpdateModelRotation(float dt)
        {
            Vector3 aimDir = GetAimDirection();
            aimRotation = Quaternion.Slerp(aimRotation, Quaternion.LookRotation(aimDir, Vector3.up),
                1f - Mathf.Exp(-aimSmoothing * dt));

            float bank = -velocity.x / moveSpeed * bankAngle;
            float roll = IsRolling ? (1f - rollTimer / rollDuration) * 360f * rollSign : 0f;
            model.rotation = aimRotation * Quaternion.Euler(0f, 0f, bank + roll);
        }

        private Vector3 GetAimDirection()
        {
            Vector3 origin = model.position;
            AimPoint = origin + Vector3.forward * aimDistance;
            if (cam == null || Mouse.current == null)
                return Vector3.forward;

            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            var plane = new Plane(Vector3.back, origin + Vector3.forward * aimDistance);
            if (!plane.Raycast(ray, out float dist))
                return Vector3.forward;

            Vector3 dir = (ray.GetPoint(dist) - origin).normalized;
            dir = Vector3.RotateTowards(Vector3.forward, dir, maxAimAngle * Mathf.Deg2Rad, 0f);
            AimPoint = origin + dir * aimDistance;
            return dir;
        }

        private void UpdateInvulnerabilityBlink()
        {
            bool visible = !Stats.IsInvulnerable || IsRolling || Mathf.Repeat(Time.time, 0.12f) < 0.07f;
            foreach (Renderer r in modelRenderers)
                if (r is not TrailRenderer)
                    r.enabled = visible;
        }

        // ───────────────────────── Dany ─────────────────────────

        /// <summary>Intenta aplicar mal. Retorna fals si la nau l'ha evitat (barrel roll, invulnerable...).</summary>
        public bool TakeHit(int damage, Vector3 point)
        {
            if (!IsAlive || IsRolling || Invincible)
                return false;
            if (!Stats.TakeDamage(damage))
                return false;

            Fx.Spawn(hitFx, point);
            if (IsAlive)
                AudioManager.Play(Sfx.PlayerHurt);
            CameraShake.Shake(0.35f);
            return true;
        }

        void IDamageable.TakeDamage(int amount, Vector3 hitPoint) => TakeHit(amount, hitPoint);

        private void OnTriggerEnter(Collider other) => HandleContact(other);
        private void OnTriggerStay(Collider other) => HandleContact(other);

        private void HandleContact(Collider other)
        {
            if (IsAlive)
                other.GetComponentInParent<IPlayerContact>()?.OnPlayerContact(this);
        }

        private void OnDied()
        {
            controlEnabled = false;
            GetComponent<Collider>().enabled = false;
            SetTrails(false);
            StartCoroutine(DeathSequence());
            GameEvents.RaisePlayerDied();
        }

        // La nau cau girant i fent petites explosions abans d'esclatar
        private IEnumerator DeathSequence()
        {
            AudioManager.Play(Sfx.PlayerDeath);
            foreach (Renderer r in modelRenderers)
                r.enabled = true;

            Vector3 fall = new(velocity.x * 0.3f, -4f, 0f);
            float t = 0f;
            float nextPuff = 0f;
            while (t < 1.1f)
            {
                t += Time.deltaTime;
                fall.y -= 9f * Time.deltaTime;
                transform.localPosition += fall * Time.deltaTime;

                // No travessa el terra: en arribar-hi s'hi queda i llisca una mica
                Vector3 lp = transform.localPosition;
                if (lp.y < crashHeight)
                {
                    lp.y = crashHeight;
                    transform.localPosition = lp;
                    fall = new Vector3(fall.x * 0.5f, 0f, 0f);
                }
                model.Rotate(0f, 0f, 540f * Time.deltaTime, Space.Self);
                if (t >= nextPuff)
                {
                    nextPuff = t + 0.15f;
                    Fx.Spawn(smallExplosionFx, model.position + Random.insideUnitSphere * 0.5f, 0.6f);
                }
                yield return null;
            }

            Fx.Spawn(deathFx, model.position, 1.5f);
            CameraShake.Shake(1f);
            model.gameObject.SetActive(false);
        }
    }
}
