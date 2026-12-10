using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RailShooter.UI
{
    /// <summary>Utilitats per construir interfícies uGUI per codi amb un estil coherent.</summary>
    public static class UiFactory
    {
        private static Sprite whiteSprite, circleSprite;

        public static Sprite White
        {
            get
            {
                if (whiteSprite == null)
                    whiteSprite = MakeSprite(4, (_, _) => 1f);
                return whiteSprite;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circleSprite == null)
                    circleSprite = MakeSprite(64, (x, y) => Mathf.Clamp01((0.47f - new Vector2(x - 0.5f, y - 0.5f).magnitude) * 64f));
                return circleSprite;
            }
        }

        public static Canvas CreateCanvas(GameObject host, int sortingOrder)
        {
            Canvas canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = host.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            Image img = NewRect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI NewText(string name, Transform parent, string value, float size,
                                              TextAlignmentOptions align)
        {
            TextMeshProUGUI t = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            t.text = value;
            t.fontSize = size;
            t.fontStyle = FontStyles.Bold | FontStyles.Italic;
            t.alignment = align;
            t.color = Color.white;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(0, 0, 30, 255);
            return t;
        }

        /// <summary>Ancora un element a un punt (anchor = pivot) amb una posició i mida.</summary>
        public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static void MakeHorizontalFill(Image img)
        {
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
        }

        /// <summary>Crea un sprite blanc amb l'alfa definida per una funció (x, y en 0..1).</summary>
        public static Sprite MakeSprite(int size, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, new Color(1, 1, 1, alpha((x + 0.5f) / size, (y + 0.5f) / size)));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
