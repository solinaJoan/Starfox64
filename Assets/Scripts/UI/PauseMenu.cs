using RailShooter.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static RailShooter.UI.UiFactory;

namespace RailShooter.UI
{
    /// <summary>Menú de pausa (ESC): continuar o tornar al menú principal.</summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private Color accent = new(1f, 0.82f, 0.3f);

        private GameObject panel;
        private bool paused;

        private void Awake()
        {
            CreateCanvas(gameObject, 200);
            gameObject.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            Build();
            panel.SetActive(false);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                SetPaused(!paused);
        }

        private void OnDestroy()
        {
            if (paused)
                SetPaused(false);
        }

        private void SetPaused(bool value)
        {
            paused = value;
            panel.SetActive(value);
            Time.timeScale = value ? 0f : 1f;
            AudioListener.pause = value;
            AudioManager.Play(Sfx.UiSelect);
        }

        private void GoToMenu()
        {
            SetPaused(false);
            GameSession.StartNewRun();
            SceneFader.FadeToScene(SceneNames.Menu);
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null)
                return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(null);
        }

        private void Build()
        {
            panel = NewImage("Panel", transform, White, new Color(0f, 0.02f, 0.08f, 0.75f)).gameObject;
            Stretch((RectTransform)panel.transform);
            panel.GetComponent<Image>().raycastTarget = true;

            TextMeshProUGUI title = NewText("Title", panel.transform, "PAUSA", 110, TextAlignmentOptions.Center);
            title.color = accent;
            Anchor(title.rectTransform, new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(800, 150));

            NewButton("Resume", "CONTINUAR", new Vector2(0.5f, 0.48f), () => SetPaused(false));
            NewButton("Menu", "MENÚ PRINCIPAL", new Vector2(0.5f, 0.36f), GoToMenu);
        }

        private void NewButton(string name, string label, Vector2 anchor, UnityEngine.Events.UnityAction onClick)
        {
            Image bg = NewImage(name, panel.transform, White, new Color(0.08f, 0.12f, 0.3f, 0.95f));
            bg.raycastTarget = true;
            Anchor(bg.rectTransform, anchor, Vector2.zero, new Vector2(560, 90));

            Button button = bg.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.6f, 1.4f, 0.8f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            button.colors = colors;
            button.onClick.AddListener(onClick);

            TextMeshProUGUI text = NewText("Label", bg.rectTransform, label, 44, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
        }
    }
}
