using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace EchoesOfTheFog.Editor
{
    public static class BlackwoodTitleSetup
    {
        internal const string ResetGameLabel = "ĐẶT LẠI GAME";
        private static readonly Color Ink = new Color(.024f, .035f, .049f);
        private static readonly Color Paper = new Color(.91f, .90f, .85f);
        private static readonly Color Amber = new Color(.86f, .66f, .41f);

        public static void AddProgressReset()
        {
            ProjectBackups.PreserveAsset(GameScenes.MainMenu, "BeforeProgressReset");
            var scene = EditorSceneManager.OpenScene(GameScenes.MainMenu);
            var canvas = Object.FindFirstObjectByType<Canvas>().transform;
            var guide = canvas.Find("Guide/Guide panel");
            var back = guide.Find("BackButton").GetComponent<Button>();
            var existing = guide.Find("ResetProgressButton");
            var reset = existing == null ? Object.Instantiate(back, guide) : existing.GetComponent<Button>();
            reset.name = "ResetProgressButton";
            reset.onClick = new Button.ButtonClickedEvent();
            Place((RectTransform)back.transform, 192, 686, 240, 58);
            Place((RectTransform)reset.transform, 462, 686, 346, 58);
            var label = reset.GetComponentInChildren<TMP_Text>();
            label.text = ResetGameLabel;
            label.enableAutoSizing = false;
            label.fontSize = 24;
            label.characterSpacing = 0;
            label.margin = Vector4.zero;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(10, 0);
            rect.offsetMax = new Vector2(-10, 0);
            if (canvas.Find("Reset confirmation") != null)
            {
                EditorSceneManager.SaveScene(scene);
                return;
            }

            var panel = ForestGameFlowSetup.Panel(canvas, "Reset confirmation", ResetGameLabel,
                "Toàn bộ mốc lưu chiến dịch sẽ bị xóa. Bạn sẽ phải bắt đầu lại từ màn Rừng.");
            var card = panel.transform.Find("Card");
            var cancel = ForestGameFlowSetup.Button(card, "CancelResetButton", "QUAY LẠI", 246);
            var confirm = ForestGameFlowSetup.Button(card, "ConfirmResetButton", ResetGameLabel, 336);
            panel.SetActive(false);

            var controller = Object.FindFirstObjectByType<MainMenuController>();
            var data = new SerializedObject(controller);
            data.FindProperty("resetPanel").objectReferenceValue = panel;
            data.FindProperty("resetButton").objectReferenceValue = reset;
            data.FindProperty("cancelResetButton").objectReferenceValue = cancel;
            data.FindProperty("confirmResetButton").objectReferenceValue = confirm;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
        }

        public static void Apply()
        {
            ProjectBackups.PreserveAsset(GameScenes.MainMenu, "BeforeBlackwoodTitle");
            var scene = EditorSceneManager.OpenScene(GameScenes.MainMenu);
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var main = canvas.transform.Find("Main");
            var content = (RectTransform)main.Find("Menu content");
            content.anchorMin = content.anchorMax = new Vector2(0, .5f);
            content.pivot = new Vector2(0, .5f);
            content.anchoredPosition = new Vector2(106, 0);
            content.sizeDelta = new Vector2(620, 620);

            var background = canvas.transform.Find("Background").GetComponent<RawImage>();
            background.color = new Color(.72f, .81f, .93f);
            var originalShade = canvas.transform.Find("Readability gradient").GetComponent<MenuGradient>();
            originalShade.left = new Color(Ink.r, Ink.g, Ink.b, .25f);
            originalShade.right = new Color(Ink.r, Ink.g, Ink.b, .16f);
            var wash = ImageUnder(main, "Blackwood shadow");
            Stretch(wash.rectTransform, 0, .25f);
            wash.color = Ink;
            var fade = ImageUnder(main, "Blackwood shadow edge");
            Stretch(fade.rectTransform, .25f, .68f);
            var gradient = fade.GetComponent<MenuGradient>() ?? fade.gameObject.AddComponent<MenuGradient>();
            gradient.left = Ink;
            gradient.right = new Color(Ink.r, Ink.g, Ink.b, 0);

            foreach (string name in new[] { "Eyebrow", "Eyebrow accent", "Invitation" })
                content.Find(name).gameObject.SetActive(false);
            main.Find("Footer").gameObject.SetActive(false);

            var title = content.Find("Title").GetComponent<TMP_Text>();
            Place(title.rectTransform, 0, 0, 615, 132);
            Style(title, "ECHOES", 106, Paper, FontStyles.Bold, 5);
            var second = content.Find("Title second line")?.GetComponent<TMP_Text>();
            if (second == null)
            {
                second = Object.Instantiate(title, content);
                second.name = "Title second line";
            }
            Place(second.rectTransform, 4, 102, 615, 102);
            Style(second, "OF THE FOG", 64, Paper, FontStyles.Normal, 8);
            var subtitle = content.Find("Subtitle").GetComponent<TMP_Text>();
            Place(subtitle.rectTransform, 5, 207, 510, 35);
            Style(subtitle, "THE EXTRACTION", 21, Amber, FontStyles.Normal, 7);
            var rule = ImageUnder(content, "Title underline", false);
            Place(rule.rectTransform, 5, 261, 64, 2);
            rule.color = Amber;

            var actions = content.Find("Menu actions") as RectTransform;
            if (actions == null)
                actions = new GameObject("Menu actions", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            actions.SetParent(content, false);
            Place(actions, 0, 287, 370, 238);
            var layout = actions.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 9;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            foreach (string name in new[] { "StartButton", "GuideButton", "CheckpointButton", "QuitButton" })
            {
                var button = (content.Find(name) ?? actions.Find(name)).GetComponent<Button>();
                button.transform.SetParent(actions, false);
                button.transform.SetAsLastSibling();
                StyleAction(button);
            }

            Place((RectTransform)content.Find("Status"), 12, 544, 600, 54);
            EditorSceneManager.SaveScene(scene);
        }

        private static void StyleAction(Button button)
        {
            var layout = button.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = 49;
            var background = button.GetComponent<Image>();
            background.sprite = null;
            background.color = Color.white;
            var fade = background.GetComponent<MenuGradient>() ?? background.gameObject.AddComponent<MenuGradient>();
            fade.left = Color.white;
            fade.right = new Color(1, 1, 1, 0);
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = new Color(1, 1, 1, 0);
            colors.highlightedColor = new Color(.61f, .45f, .25f, .34f);
            colors.selectedColor = new Color(.70f, .50f, .27f, .44f);
            colors.pressedColor = new Color(.74f, .53f, .28f, .55f);
            colors.disabledColor = new Color(1, 1, 1, 0);
            colors.fadeDuration = .14f;
            button.colors = colors;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            Style(label, label.text, 25, Paper, FontStyles.Normal, 2.1f);
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(20, 0);
            rect.offsetMax = new Vector2(-12, 0);
            foreach (Transform child in button.transform)
                if (child != label.transform) child.gameObject.SetActive(false);
        }

        private static void Style(TMP_Text label, string text, float size, Color color, FontStyles style, float spacing)
        {
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.characterSpacing = spacing;
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static Image ImageUnder(Transform parent, string name, bool behind = true)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.GetComponent<Image>();
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            if (behind) image.transform.SetAsFirstSibling();
            image.raycastTarget = false;
            return image;
        }

        private static void Stretch(RectTransform rect, float left, float right)
        {
            rect.anchorMin = new Vector2(left, 0);
            rect.anchorMax = new Vector2(right, 1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
