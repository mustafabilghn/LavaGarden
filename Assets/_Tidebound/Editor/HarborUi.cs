using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tidebound.EditorTools
{
    /// <summary>Ekran arayüzü ve dünyadaki küçük etiketler.</summary>
    internal sealed class HarborUi
    {
        public static readonly Color Ink = new Color(0.06f, 0.13f, 0.22f, 0.84f);

        private readonly TMP_FontAsset font;
        private readonly Material outline;

        public readonly Sprite Panel = HarborAssets.Panel();
        public readonly Sprite Ring = HarborAssets.RingSprite();
        public readonly Sprite Disc = HarborAssets.Disc();
        public readonly Sprite Coin = HarborAssets.Coin();
        public readonly Sprite Fish = HarborAssets.FishIcon();

        public HarborUi()
        {
            font = HarborAssets.Font();
            outline = HarborAssets.OutlineText(font);
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public Image Image(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Sprite sprite, Color color)
        {
            RectTransform rect = Rect(name, parent, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sprite == Panel)
            {
                image.type = UnityEngine.UI.Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1f;
            }

            return image;
        }

        public TextMeshProUGUI Text(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, string value,
            float fontSize, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool outlined = false)
        {
            RectTransform rect = Rect(name, parent, anchor, position, size);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSharedMaterial = outlined ? outline : font.material;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        /// <summary>Metin alanına sığmazsa küçülür.</summary>
        public static void Fit(TMP_Text text, float smallest)
        {
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = smallest;
            text.enableAutoSizing = true;
        }

        /// <summary>Dünyada kameraya dönen küçük panel; 100 piksel = 1 birim x <paramref name="scale"/>.</summary>
        public RectTransform WorldPanel(string name, Transform parent, Vector3 position, Vector2 size, float scale, Camera viewer)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = viewer;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one * (0.01f * scale);
            rect.position = position;
            rect.rotation = viewer.transform.rotation;

            var billboard = go.AddComponent<Billboard>();
            HarborWiring.Set(billboard, "viewer", viewer.transform);
            return rect;
        }
    }
}
