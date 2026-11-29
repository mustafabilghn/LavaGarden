using System.Linq;
using LavaGarden.Construction;
using LavaGarden.Core;
using LavaGarden.Items;
using LavaGarden.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LavaGarden.EditorTools
{
    /// <summary>Screen-space HUD, laid out for 1280 x 720 and scaled by the Canvas Scaler.</summary>
    internal static class HudBuilder
    {
        public sealed class Sprites
        {
            public Sprite Panel, Square, Circle, Water, Basalt, Workshop;
        }

        private static readonly Color Cream = EditorAssets.Hex("#FFF4DC");
        private static readonly Color Brown = EditorAssets.Hex("#4A2E23");
        private static readonly Color Orange = EditorAssets.Hex("#FF8A2A");
        private static readonly Color Green = EditorAssets.Hex("#3E8E41");

        public static void Build(GameBalance balance, PlayerInventory inventory, ConstructionSite site, Sprites sprites)
        {
            var canvasObject = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.layer = LayerMask.NameToLayer("UI");
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform safe = Rect("SafeArea", canvasObject.transform, Vector2.zero, Vector2.zero, Vector2.zero,
                Vector2.zero);
            safe.anchorMax = Vector2.one;
            safe.gameObject.AddComponent<SafeAreaFitter>();

            RectTransform water = Counter(safe, "WaterPanel", sprites.Panel, sprites.Water, "Water",
                new Vector2(16f, -16f), out TMP_Text waterValue);
            RectTransform basalt = Counter(safe, "BasaltPanel", sprites.Panel, sprites.Basalt, "Basalt",
                new Vector2(16f, -104f), out TMP_Text basaltValue);

            // Construction panel, top right.
            RectTransform build = Panel(safe, "ConstructionPanel", sprites.Panel, new Vector2(1f, 1f),
                new Vector2(-16f, -16f), new Vector2(340f, 132f), Cream);
            Icon(build, "Icon", sprites.Workshop, new Vector2(0f, 1f), new Vector2(14f, -14f), 58f);
            TMP_Text title = Text(build, "Title", "Workshop", 30f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(84f, -12f), new Vector2(240f, 36f), Brown);
            TMP_Text requirement = Text(build, "Requirement", "Basalt 0/16", 22f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(84f, -48f), new Vector2(240f, 28f), Brown);

            RectTransform track = Panel(build, "BarTrack", sprites.Panel, new Vector2(0f, 0f),
                new Vector2(16f, 18f), new Vector2(236f, 28f), new Color(Brown.r, Brown.g, Brown.b, 0.25f));
            track.GetComponent<Image>().pixelsPerUnitMultiplier = 2.4f;
            RectTransform fill = Rect("BarFill", track, Vector2.zero, Vector2.zero, new Vector2(4f, 4f),
                new Vector2(228f, 20f));
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.sprite = sprites.Square;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillAmount = 0f;
            fillImage.color = Orange;
            fillImage.raycastTarget = false;
            TMP_Text percent = Text(build, "Percent", "0%", 24f, TextAlignmentOptions.Right,
                new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(68f, 32f), Brown);

            // Completion banner.
            RectTransform banner = Panel(safe, "CompleteBanner", sprites.Panel, new Vector2(0.5f, 1f),
                new Vector2(0f, -170f), new Vector2(520f, 96f), Green);
            TMP_Text bannerText = Text(banner, "Message", "Workshop complete!", 44f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 70f), Cream);
            banner.gameObject.SetActive(false);

            // Keyboard hint, swapped for the stick on touch devices.
            RectTransform hint = Panel(safe, "KeyboardHint", sprites.Panel, new Vector2(0.5f, 0f),
                new Vector2(0f, 16f), new Vector2(430f, 46f), new Color(Cream.r, Cream.g, Cream.b, 0.85f));
            Text(hint, "Message", "Move with WASD or arrow keys", 22f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 40f), Brown);

            RectTransform stick = Rect("TouchStick", safe, Vector2.zero, new Vector2(0.5f, 0.5f),
                new Vector2(150f, 150f), new Vector2(200f, 200f));
            var ring = stick.gameObject.AddComponent<Image>();
            ring.sprite = sprites.Circle;
            ring.color = new Color(Brown.r, Brown.g, Brown.b, 0.35f);
            ring.raycastTarget = false;
            RectTransform handle = Rect("Handle", stick, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(110f, 110f));
            var knob = handle.gameObject.AddComponent<Image>();
            knob.sprite = sprites.Circle;
            knob.color = new Color(Cream.r, Cream.g, Cream.b, 0.9f);
            var onScreen = handle.gameObject.AddComponent<OnScreenStick>();
            onScreen.movementRange = 60f;
            onScreen.controlPath = "<Gamepad>/leftStick";
            stick.gameObject.SetActive(false);

            var hud = canvasObject.AddComponent<HudController>();
            EditorAssets.Assign(hud,
                ("balance", balance), ("inventory", inventory), ("site", site),
                ("waterValue", waterValue), ("basaltValue", basaltValue),
                ("waterPanel", water), ("basaltPanel", basalt),
                ("buildingTitle", title), ("buildingRequirement", requirement), ("buildingPercent", percent),
                ("buildingBar", fillImage), ("completeBanner", banner.gameObject), ("completeText", bannerText));

            var touch = canvasObject.AddComponent<TouchControls>();
            EditorAssets.Assign(touch, ("stickRoot", stick.gameObject), ("keyboardHint", hint.gameObject));

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            AssignUiActions(eventSystem.GetComponent<InputSystemUIInputModule>());
        }

        /// <summary>Points the UI module at the project's own "UI" action map, so the scene holds real asset references.</summary>
        private static void AssignUiActions(InputSystemUIInputModule module)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(IslandSceneBuilder.InputActionsPath);
            InputActionAsset actions = assets.OfType<InputActionAsset>().First();

            Object Reference(string name) =>
                assets.OfType<InputActionReference>().First(r => r.name == "UI/" + name);

            EditorAssets.Assign(module,
                ("m_ActionsAsset", actions),
                ("m_PointAction", Reference("Point")),
                ("m_LeftClickAction", Reference("Click")),
                ("m_RightClickAction", Reference("RightClick")),
                ("m_MiddleClickAction", Reference("MiddleClick")),
                ("m_ScrollWheelAction", Reference("ScrollWheel")),
                ("m_MoveAction", Reference("Navigate")),
                ("m_SubmitAction", Reference("Submit")),
                ("m_CancelAction", Reference("Cancel")));
        }

        private static RectTransform Counter(Transform parent, string name, Sprite panel, Sprite icon, string caption,
            Vector2 position, out TMP_Text value)
        {
            RectTransform root = Panel(parent, name, panel, new Vector2(0f, 1f), position, new Vector2(216f, 78f),
                Cream);
            Icon(root, "Icon", icon, new Vector2(0f, 0.5f), new Vector2(12f, 0f), 56f);
            Text(root, "Caption", caption, 20f, TextAlignmentOptions.Left, new Vector2(0f, 1f),
                new Vector2(82f, -8f), new Vector2(126f, 26f), Brown);
            value = Text(root, "Value", "0/0", 34f, TextAlignmentOptions.Left, new Vector2(0f, 0f),
                new Vector2(82f, 6f), new Vector2(126f, 40f), Brown);
            return root;
        }

        private static RectTransform Panel(Transform parent, string name, Sprite sprite, Vector2 anchor,
            Vector2 position, Vector2 size, Color color)
        {
            RectTransform rect = Rect(name, parent, anchor, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static void Icon(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 position,
            float size)
        {
            RectTransform rect = Rect(name, parent, anchor, anchor, position, Vector2.one * size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private static TMP_Text Text(Transform parent, string name, string content, float size,
            TextAlignmentOptions alignment, Vector2 anchor, Vector2 position, Vector2 box, Color color)
        {
            RectTransform rect = Rect(name, parent, anchor, anchor, position, box);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.text = content;
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.alignment = alignment;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size)
        {
            var item = new GameObject(name, typeof(RectTransform));
            item.layer = parent.gameObject.layer;
            var rect = (RectTransform)item.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
