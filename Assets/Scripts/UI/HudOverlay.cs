using RailShooter.Core;
using RailShooter.Enemies;
using RailShooter.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static RailShooter.UI.UiFactory;

namespace RailShooter.UI
{
    /// <summary>
    /// Elements del HUD que complementen <see cref="GameHUD"/>: punt de mira, missatges centrals,
    /// barra de vida del boss, nivell del làser i ajuda de controls.
    /// </summary>
    public class HudOverlay : MonoBehaviour
    {
        [SerializeField] private Color accent = new(1f, 0.82f, 0.3f);
        [SerializeField] private Color reticleColor = new(0.5f, 1f, 0.5f, 0.9f);
        [SerializeField] private float controlsHintDuration = 9f;

        private RectTransform root;
        private RectTransform reticle;
        private TextMeshProUGUI message;
        private CanvasGroup messageGroup;
        private float messageTime, messageDuration;
        private RectTransform bossGroup;
        private Image bossFill;
        private float bossShown, bossTarget;
        private TextMeshProUGUI laserText;
        private CanvasGroup hintGroup;
        private int shownLaser = -1;

        private void Awake()
        {
            CreateCanvas(gameObject, 110);
            root = (RectTransform)transform;
            BuildReticle();
            BuildMessage();
            BuildBossBar();
            BuildLaserLevel();
            BuildControlsHint();
        }

        private void OnEnable()
        {
            GameEvents.MessageRequested += ShowMessage;
            GameEvents.BossSpawned += OnBossSpawned;
        }

        private void OnDisable()
        {
            GameEvents.MessageRequested -= ShowMessage;
            GameEvents.BossSpawned -= OnBossSpawned;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool paused = Time.timeScale == 0f;

            // El cursor del sistema s'amaga durant el joc: el substitueix el punt de mira
            Cursor.visible = paused;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Confined;
            PlayerShip ship = PlayerShip.Instance;
            reticle.gameObject.SetActive(!paused && ship != null && ship.IsAlive);
            if (Mouse.current != null && reticle.gameObject.activeSelf)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, Mouse.current.position.ReadValue(), null, out Vector2 p);
                reticle.anchoredPosition = p;
                reticle.localRotation = Quaternion.Euler(0f, 0f, Time.time * 60f);
            }

            // Missatge central: entra gran i s'encongeix, i s'esvaeix al final
            if (messageTime < messageDuration)
            {
                messageTime += dt;
                float inK = Mathf.Clamp01(messageTime / 0.25f);
                float outK = Mathf.Clamp01((messageDuration - messageTime) / 0.4f);
                messageGroup.alpha = Mathf.Min(inK, outK);
                message.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, 1f - (1f - inK) * (1f - inK));
            }
            else
            {
                messageGroup.alpha = 0f;
            }

            // Barra del boss
            if (bossGroup.gameObject.activeSelf)
            {
                bossShown = Mathf.MoveTowards(bossShown, bossTarget, dt * 0.8f);
                bossFill.fillAmount = bossShown;
            }

            if (shownLaser != GameSession.LaserLevel)
            {
                shownLaser = GameSession.LaserLevel;
                laserText.text = "LÀSER  " + new string('■', shownLaser + 1) + "<color=#FFFFFF33>" + new string('■', GameSession.MaxLaserLevel - shownLaser) + "</color>";
            }

            if (hintGroup.alpha > 0f)
                hintGroup.alpha = Mathf.Clamp01((controlsHintDuration - Time.timeSinceLevelLoad) / 1.5f);
        }

        private void OnDestroy()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        private void ShowMessage(string text, float duration)
        {
            message.text = text;
            messageTime = 0f;
            messageDuration = duration;
        }

        private void OnBossSpawned(BossController boss)
        {
            bossGroup.gameObject.SetActive(true);
            bossShown = 0f;
            bossTarget = 1f;
            boss.HealthChanged += f => bossTarget = f;
        }

        // ───────────────────────── Construcció ─────────────────────────

        private void BuildReticle()
        {
            reticle = NewRect("Reticle", root);
            Anchor(reticle, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
            reticle.anchorMin = reticle.anchorMax = new Vector2(0.5f, 0.5f);

            Sprite ring = MakeSprite(64, (x, y) =>
            {
                float d = new Vector2(x - 0.5f, y - 0.5f).magnitude;
                float ringA = Mathf.Clamp01((0.05f - Mathf.Abs(d - 0.4f)) * 64f);
                bool gap = Mathf.Abs(x - 0.5f) < 0.08f || Mathf.Abs(y - 0.5f) < 0.08f;
                return gap ? 0f : ringA;
            });
            Image img = NewImage("Ring", reticle, ring, reticleColor);
            Stretch(img.rectTransform);
            Image dot = NewImage("Dot", reticle, Circle, reticleColor);
            Anchor(dot.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 8));
        }

        private void BuildMessage()
        {
            message = NewText("Message", root, "", 84, TextAlignmentOptions.Center);
            message.textWrappingMode = TextWrappingModes.Normal;
            Anchor(message.rectTransform, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1600, 300));
            message.color = accent;
            messageGroup = message.gameObject.AddComponent<CanvasGroup>();
            messageGroup.alpha = 0f;
        }

        private void BuildBossBar()
        {
            bossGroup = NewRect("BossBar", root);
            Anchor(bossGroup, new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(900, 70));

            TextMeshProUGUI label = NewText("Label", bossGroup, "NUCLI ENEMIC", 30, TextAlignmentOptions.Center);
            label.color = new Color(1f, 0.4f, 0.3f);
            Anchor(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, 8), new Vector2(600, 40));

            Image frame = NewImage("Frame", bossGroup, White, accent);
            Anchor(frame.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(900, 30));
            Image bg = NewImage("Background", frame.rectTransform, White, new Color(0.05f, 0.02f, 0.05f, 0.9f));
            Stretch(bg.rectTransform, 4f);
            bossFill = NewImage("Fill", frame.rectTransform, White, new Color(1f, 0.25f, 0.2f));
            Stretch(bossFill.rectTransform, 6f);
            MakeHorizontalFill(bossFill);
            bossGroup.gameObject.SetActive(false);
        }

        private void BuildLaserLevel()
        {
            laserText = NewText("Laser", root, "", 30, TextAlignmentOptions.Left);
            laserText.color = new Color(0.55f, 1f, 0.55f);
            Anchor(laserText.rectTransform, new Vector2(0f, 1f), new Vector2(64, -160), new Vector2(400, 40));
        }

        private void BuildControlsHint()
        {
            TextMeshProUGUI hint = NewText("Controls", root,
                "WASD moure   ·   RATOLÍ apuntar   ·   CLIC ESQ. làser   ·   CLIC DRET bomba   ·   Q / E barrel roll   ·   ESC pausa",
                26, TextAlignmentOptions.Center);
            hint.color = new Color(1f, 1f, 1f, 0.85f);
            Anchor(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(1800, 40));
            hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hintGroup.alpha = 1f;
        }
    }
}
