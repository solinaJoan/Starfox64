using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RailShooter.Core
{
    /// <summary>
    /// Fosa a negre entre escenes, perquè cap canvi (reaparició, game over, victòria) sigui instantani.
    /// Es crea sola la primera vegada i persisteix entre escenes.
    /// </summary>
    public class SceneFader : MonoBehaviour
    {
        private const float DefaultDuration = 0.6f;

        private static SceneFader instance;
        private Image overlay;
        private bool busy;

        public static void FadeToScene(string scene, float duration = DefaultDuration)
        {
            Instance.StartCoroutine(Instance.FadeRoutine(scene, duration));
        }

        private static SceneFader Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject(nameof(SceneFader));
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<SceneFader>();
                    instance.Build();
                }
                return instance;
            }
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var img = new GameObject("Overlay", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(transform, false);
            img.rectTransform.anchorMin = Vector2.zero;
            img.rectTransform.anchorMax = Vector2.one;
            img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
            img.color = new Color(0, 0, 0, 0);
            img.raycastTarget = false;
            overlay = img;
        }

        private IEnumerator FadeRoutine(string scene, float duration)
        {
            if (busy)
                yield break;
            busy = true;

            yield return Fade(0f, 1f, duration);
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync(scene);
            yield return Fade(1f, 0f, duration);

            busy = false;
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                overlay.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t / duration));
                yield return null;
            }
            overlay.color = new Color(0, 0, 0, to);
        }
    }
}
