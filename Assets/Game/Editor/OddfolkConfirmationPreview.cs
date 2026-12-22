using System;
using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace EchoesOfTheFog.Editor
{
    public static class OddfolkConfirmationPreview
    {
        private const string Art = "Assets/Game/ThirdParty/OddfolkUI/Resources/OddfolkUI/";

        private static readonly Color Paper = new Color(.92f, .92f, .87f);
        private static readonly Color Mist = new Color(.76f, .90f, .89f);
        private static readonly Color Accent = new Color(.84f, .70f, .47f);

        public static void Apply()
        {
            var frame = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Painted/ApprovedDuskPanel.png");
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Icons/triangle-alert.png");
            if (frame == null || icon == null)
                throw new InvalidOperationException("Oddfolk confirmation textures are missing.");

            foreach (var path in new[] { GameScenes.MainMenu, GameScenes.Forest, GameScenes.Village })
            {
                ProjectBackups.PreserveAsset(path, "BeforeOddfolkConfirmationPreview");
                ProjectBackups.PreserveAsset(path, "BeforeOddfolkButtonPreview");
                ProjectBackups.PreserveAsset(path, "BeforeOddfolkPanelUnification");
                var scene = EditorSceneManager.OpenScene(path);
                var panels = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<RectTransform>(true)).ToArray();
                var village = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<VillageRoute>(true)).FirstOrDefault();
                foreach (var panel in panels)
                {
                    StyleHudPadding(panel);
                    StyleHudTypography(panel);
                    if (panel.name == "Guide panel")
                        StylePanel(panel, frame, true);
                    else if (panel.name == "Story panel")
                        StyleStory(panel, frame);
                    else if (panel.name is "Reset confirmation" or "Leave confirmation" or "Pause" or "Game Over" or "Blackwood victory" or "Forest completed" or "Victory")
                    {
                        var card = panel.Find("Card") ?? panel.Find("Forest completed panel");
                        if (card == null) continue;
                        StylePanel(card, frame, false);
                        StyleResult(panel.name, card);
                        if (panel.name == "Reset confirmation")
                            card.Find("Title").GetComponent<TMP_Text>().text = BlackwoodTitleSetup.ResetGameLabel;
                        if (panel.name is "Reset confirmation" or "Leave confirmation")
                        {
                            var marker = GetImage(card, "Oddfolk warning icon", icon, Accent);
                            var rect = marker.rectTransform;
                            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
                            rect.sizeDelta = new Vector2(25, 25);
                            rect.anchoredPosition = new Vector2(0, -47);
                            PlaceFromTop(card, "Title", 60);
                        }
                    }
                }

                foreach (var button in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Button>(true)))
                {
                    if (button.transform.parent.name == "Menu actions")
                    {
                        RestoreTitleButton(button);
                        continue;
                    }
                    string glyph = button.name switch
                    {
                        "ResumeButton" or "ContinueVillageButton" or "ContinueStoryButton" => "play",
                        "ResetProgressButton" or "PauseRestartButton" or "RetryButton" or "CancelLeaveButton" or "CancelResetButton" => "rotate-ccw",
                        "ConfirmLeaveButton" or "ConfirmResetButton" => "triangle-alert",
                        "PauseMenuButton" or "DeathMenuButton" or "VictoryMenuButton" or "ForestMenuButton" => "map-pin",
                        "BackButton" or "StoryBackButton" => "x",
                        "AudioSettingsButton" => "volume-2",
                        "AudioBackButton" => "x",
                        _ => null
                    };
                    if (glyph != null) StyleButton(button, glyph);
                    if (button.name is "ResetProgressButton" or "ConfirmResetButton")
                        button.GetComponentInChildren<TMP_Text>(true).text = BlackwoodTitleSetup.ResetGameLabel;
                }
                if (village != null && village.objectiveLabel.transform.parent.Find("Objective background") is RectTransform villageCard)
                {
                    StyleVillageObjective(village, villageCard);
                    StyleObjective(villageCard, villageCard.parent.Find("LÀNG BLACKWOOD").GetComponent<TMP_Text>(),
                        village.objectiveLabel, village.detailLabel);
                }
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static void StyleResult(string panelName, Transform card)
        {
            string icon = panelName switch
            {
                "Forest completed" or "Blackwood victory" or "Victory" => "circle-check",
                "Pause" => "pause",
                "Game Over" => "octagon-x",
                _ => null
            };
            if (icon == null) return;
            var marker = GetImage(card, "Oddfolk panel icon", Load("Icons/" + icon + ".png"),
                panelName == "Game Over" ? new Color(.94f, .57f, .50f) : Mist).rectTransform;
            marker.anchorMin = marker.anchorMax = new Vector2(.5f, 1);
            marker.sizeDelta = new Vector2(28, 28);
            marker.anchoredPosition = new Vector2(0, -50);
            string titleName = panelName == "Forest completed" ? "Completed title" : "Title";
            var title = card.Find(titleName).GetComponent<TMP_Text>();
            title.alignment = TextAlignmentOptions.Center;
            title.fontStyle = FontStyles.Normal;
            title.fontSize = 40;
            PlaceFromTop(card, titleName, 72);

            string bodyName = panelName == "Forest completed" ? "Completed description" : "Description";
            var body = card.Find(bodyName).GetComponent<TMP_Text>();
            body.alignment = TextAlignmentOptions.Center;
            body.fontSize = 24;
            PlaceFromTop(card, bodyName, 146);
            if (panelName == "Blackwood victory")
                NarrativeContentSetup.StyleVictoryDescription(card);

            if (panelName == "Forest completed")
            {
                if (card.Find("ContinueVillageButton") is RectTransform continueButton)
                    continueButton.anchoredPosition = new Vector2(120, -305);
                ((RectTransform)card.Find("ForestMenuButton")).anchoredPosition = new Vector2(500, -305);
            }
        }

        internal static void StyleHudTypography(RectTransform panel)
        {
            switch (panel.name)
            {
                case "Player vitals":
                    StyleLabel(panel, "Health", 23, Paper);
                    var stamina = StyleLabel(panel, "Stamina", 22, Paper).rectTransform;
                    stamina.anchoredPosition = new Vector2(50, stamina.anchoredPosition.y);
                    stamina.sizeDelta = new Vector2(238, 30);
                    PlaceHudIcon(panel, "leaf", "Stamina icon", 18, 82, Mist);
                    break;
                case "Supplies inventory":
                    StyleLabel(panel, "Inventory label", 23, Paper);
                    if (panel.Find("Spore status") != null)
                    {
                        var status = StyleLabel(panel, "Spore status", 22, Mist).rectTransform;
                        status.anchoredPosition = new Vector2(47, status.anchoredPosition.y);
                        status.sizeDelta = new Vector2(295, status.sizeDelta.y);
                        PlaceHudIcon(panel, "sparkles", "Spore icon", 19, 117, Mist);
                    }
                    break;
                case "Current objective":
                    StyleObjective(panel, panel.Find("Objective heading").GetComponent<TMP_Text>(),
                        panel.Find("Objective").GetComponent<TMP_Text>(), panel.Find("Objective distance").GetComponent<TMP_Text>());
                    break;
                case "Interaction prompt":
                case "Interaction card":
                case "Pickup feedback":
                case "Survivor dialogue":
                    var label = panel.GetComponentInChildren<TMP_Text>(true);
                    label.color = Paper;
                    label.fontSize = 23;
                    break;
            }
        }

        private static void StyleObjective(RectTransform panel, TMP_Text area, TMP_Text objective, TMP_Text detail)
        {
            area.fontSize = 21;
            area.color = Mist;
            area.fontStyle = FontStyles.Bold;
            area.margin = new Vector4(30, 0, 0, 0);
            objective.fontSize = 27;
            objective.color = Paper;
            objective.fontStyle = FontStyles.Bold;
            detail.fontSize = 22;
            detail.color = Mist;
            PlaceHudIcon(panel, "map-pin", "Area icon", 20, 31, Mist);
        }

        private static TMP_Text StyleLabel(Transform parent, string name, float size, Color color)
        {
            var label = parent.Find(name).GetComponent<TMP_Text>();
            label.fontSize = size;
            label.color = color;
            return label;
        }

        private static void PlaceHudIcon(Transform panel, string glyph, string name, float left, float top, Color tint)
        {
            var rect = GetImage(panel, name, Load("Icons/" + glyph + ".png"), tint).rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, .5f);
            rect.sizeDelta = new Vector2(20, 20);
            rect.anchoredPosition = new Vector2(left, -top);
        }

        private static void StyleHudPadding(RectTransform panel)
        {
            switch (panel.name)
            {
                case "Player vitals":
                    panel.sizeDelta = new Vector2(310, 132);
                    PlaceFromTop(panel, "Health", 16);
                    PlaceFromTop(panel, "Health icon", 20);
                    PlaceFromTop(panel, "Stamina", 69);
                    foreach (RectTransform track in panel.Cast<Transform>().OfType<RectTransform>().Where(child => child.name == "Track"))
                    {
                        float top = track.GetSiblingIndex() == panel.Find("Track").GetSiblingIndex() ? 49 : 99;
                        track.anchoredPosition = new Vector2(22, -top);
                        track.sizeDelta = new Vector2(266, track.sizeDelta.y);
                    }
                    break;
                case "Supplies inventory":
                    panel.sizeDelta = new Vector2(366, panel.Find("Spore status") != null ? 152 : 110);
                    PlaceFromTop(panel, "Inventory label", 16);
                    PlaceFromTop(panel, "Ammo icon", 29);
                    PlaceFromTop(panel, "Aid icon", 58);
                    break;
                case "Current objective":
                    panel.sizeDelta = new Vector2(620, 164);
                    PlaceFromTop(panel, "Objective heading", 18);
                    PlaceFromTop(panel, "Objective", 53);
                    PlaceFromTop(panel, "Objective distance", 116);
                    break;
                case "Interaction card":
                case "Interaction prompt":
                case "Truck prompt":
                    PadMessage(panel, 72, 64);
                    break;
                case "Pickup feedback":
                    PadMessage(panel, 150, 58);
                    break;
                case "Survivor dialogue":
                    PadMessage(panel, 222, 88);
                    break;
            }
        }

        private static void PadMessage(RectTransform panel, float bottom, float height)
        {
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, height);
            panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, bottom);
            var label = panel.GetComponentInChildren<TMP_Text>(true);
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(24, 10);
            rect.offsetMax = new Vector2(-24, -10);
            label.alignment = TextAlignmentOptions.Center;
        }

        private static void StyleVillageObjective(VillageRoute route, RectTransform panel)
        {
            panel.sizeDelta = new Vector2(640, 176);
            var heading = panel.parent.Find("LÀNG BLACKWOOD") as RectTransform;
            if (heading != null)
                heading.anchoredPosition = new Vector2(-48, -38);
            route.objectiveLabel.rectTransform.anchoredPosition = new Vector2(-48, -74);
            route.detailLabel.rectTransform.anchoredPosition = new Vector2(-48, -131);
        }

        private static void StyleStory(Transform panel, Texture2D frame)
        {
            StylePanel(panel, frame, false);
            foreach (string name in new[] { "Story eyebrow", "Story title", "Story role" })
                panel.Find(name).GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;

            var title = panel.Find("Story title").GetComponent<TMP_Text>();
            title.fontSize = 46;
            title.fontStyle &= ~FontStyles.Bold;
            PlaceFromTop(panel, "Story eyebrow", 62);
            PlaceFromTop(panel, "Story title", 104);
            PlaceFromTop(panel, "Story role", 171);
            PlaceFromTop(panel, "Story body", 231);
            panel.Find("Story body").GetComponent<TMP_Text>().alignment = TextAlignmentOptions.TopJustified;
            PlaceFromTop(panel, "First objective", 554);
            PlaceFromTop(panel, "ContinueStoryButton", 653);
            PlaceFromTop(panel, "StoryBackButton", 653);
            PlaceFromTop(panel, "Story cancel hint", 744);
            panel.Find("Story eyebrow").GetComponent<TMP_Text>().color = Mist;
            panel.Find("Story role").GetComponent<TMP_Text>().color = Mist;
            panel.Find("Story cancel hint").GetComponent<TMP_Text>().color = Mist;

            var objective = panel.Find("First objective");
            objective.GetComponent<Image>().color = new Color(.27f, .37f, .48f, .42f);
            objective.Find("First objective heading").GetComponent<TMP_Text>().color = Mist;
        }

        internal static void StylePanel(Transform card, Texture2D frame, bool guide)
        {
            var backdrop = GetImage(card, "Oddfolk frame", frame, new Color(.68f, .87f, .86f));
            var bounds = backdrop.rectTransform;
            bounds.anchorMin = Vector2.zero;
            bounds.anchorMax = Vector2.one;
            bounds.offsetMin = new Vector2(-12, -10);
            bounds.offsetMax = new Vector2(12, 10);
            backdrop.transform.SetAsFirstSibling();

            var fill = card.GetComponent<Image>();
            fill.color = Color.clear;
            fill.raycastTarget = false;
            foreach (Transform child in card)
            {
                if (child.name.StartsWith("Edge ", StringComparison.Ordinal) ||
                    child.name is "Card accent" or "Divider" or "Oddfolk divider")
                    child.gameObject.SetActive(false);
            }

            foreach (var label in card.GetComponentsInChildren<TMP_Text>(true))
            {
                label.color = Paper;
                if (label.name is "Title" or "Guide title")
                {
                    label.fontStyle &= ~FontStyles.Bold;
                    label.fontSize = 42;
                }
            }

            PlaceFromTop(card, "Escape hint", 467);
            if (guide)
            {
                PlaceFromTop(card, "Guide title", 63);
                PlaceFromTop(card, "Guide intro", 126);
                PlaceFromTop(card, "BackButton", 673);
                PlaceFromTop(card, "ResetProgressButton", 673);
                PlaceFromTop(card, "Back shortcut", 750);
                card.Find("Guide title").GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
                card.Find("Guide intro").GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
                foreach (var key in card.GetComponentsInChildren<TMP_Text>(true).Where(label => label.name == "Key"))
                {
                    var keycap = key.transform.parent.GetComponent<Image>();
                    keycap.color = new Color(.28f, .34f, .47f, .38f);
                    foreach (Transform edge in keycap.transform)
                        if (edge.name.StartsWith("Edge ", StringComparison.Ordinal))
                            edge.GetComponent<Image>().color = new Color(Mist.r, Mist.g, Mist.b, .20f);
                }
            }
        }

        private static void PlaceFromTop(Transform panel, string name, float top)
        {
            if (panel.Find(name) is RectTransform item)
                item.anchoredPosition = new Vector2(item.anchoredPosition.x, -top);
        }

        private static Texture2D Load(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + path);

        internal static void StyleButton(Button button, string glyph)
        {
            var fill = button.GetComponent<Image>();
            fill.sprite = null;
            fill.color = Color.clear;
            var oldGradient = fill.GetComponent<MenuGradient>();
            if (oldGradient != null) oldGradient.enabled = false;
            var border = button.GetComponent<Outline>();
            if (border != null) border.enabled = false;

            var brush = GetImage(button.transform, "Oddfolk selection brush", Load("Painted/ApprovedNeutralBrush.png"),
                new Color(.46f, .86f, .75f, .66f));
            brush.rectTransform.anchorMin = Vector2.zero;
            brush.rectTransform.anchorMax = Vector2.one;
            brush.rectTransform.offsetMin = new Vector2(2, 2);
            brush.rectTransform.offsetMax = new Vector2(-2, -2);
            // Trim the transparent padding in the painted texture while keeping it inside the border.
            brush.uvRect = new Rect(.025f, .12f, .95f, .76f);
            brush.transform.SetAsFirstSibling();
            SetHover(button, brush);

            const float borderWidth = 1.6f;
            var borderColor = new Color(.59f, .82f, .77f, .65f);
            for (int edge = 0; edge < 4; edge++)
            {
                var line = GetImage(button.transform, "Oddfolk button border " + edge, Texture2D.whiteTexture, borderColor);
                var lineRect = line.rectTransform;
                if (edge < 2)
                {
                    lineRect.anchorMin = new Vector2(0, edge);
                    lineRect.anchorMax = new Vector2(1, edge);
                    lineRect.pivot = new Vector2(.5f, edge);
                    lineRect.sizeDelta = new Vector2(0, borderWidth);
                }
                else
                {
                    int side = edge - 2;
                    lineRect.anchorMin = new Vector2(side, 0);
                    lineRect.anchorMax = new Vector2(side, 1);
                    lineRect.pivot = new Vector2(side, .5f);
                    lineRect.sizeDelta = new Vector2(borderWidth, -2 * borderWidth);
                }
                lineRect.anchoredPosition = Vector2.zero;
            }

            var icon = GetImage(button.transform, "Oddfolk button icon", Load("Icons/" + glyph + ".png"), Mist);
            var rect = icon.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, .5f);
            rect.sizeDelta = new Vector2(20, 20);
            rect.anchoredPosition = new Vector2(23, 0);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.color = Paper;
            label.fontStyle &= ~FontStyles.Bold;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.fontSize = Mathf.Min(24, label.fontSize);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(44, 0);
            label.rectTransform.offsetMax = new Vector2(-9, 0);
            label.transform.SetAsLastSibling();
        }

        internal static void RestoreTitleButton(Button button)
        {
            var fill = button.GetComponent<Image>();
            fill.color = Color.clear;
            var oldGradient = fill.GetComponent<MenuGradient>();
            if (oldGradient != null) oldGradient.enabled = false;
            var outline = fill.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            foreach (string name in new[] { "Oddfolk selection brush", "Oddfolk button icon" })
            {
                var item = button.transform.Find(name);
                if (item != null) item.gameObject.SetActive(false);
            }

            var hover = GetImage(button.transform, "Title hover", Texture2D.whiteTexture, new Color(.68f, .49f, .30f, .52f));
            hover.rectTransform.anchorMin = Vector2.zero;
            hover.rectTransform.anchorMax = Vector2.one;
            hover.rectTransform.offsetMin = hover.rectTransform.offsetMax = Vector2.zero;
            hover.transform.SetAsFirstSibling();
            var fade = hover.GetComponent<MenuGradient>() ?? hover.gameObject.AddComponent<MenuGradient>();
            fade.left = Color.white;
            fade.right = new Color(1, 1, 1, 0);
            SetHover(button, hover);

            var label = button.GetComponentInChildren<TMP_Text>(true);
            var guideLabel = button.transform.parent.Find("GuideButton").GetComponentInChildren<TMP_Text>(true);
            label.font = guideLabel.font;
            label.fontSharedMaterial = guideLabel.fontSharedMaterial;
            label.fontSize = guideLabel.fontSize;
            label.color = guideLabel.color;
            label.fontStyle = guideLabel.fontStyle;
            label.characterSpacing = guideLabel.characterSpacing;
            label.textWrappingMode = guideLabel.textWrappingMode;
            label.alignment = guideLabel.alignment;
            label.enableAutoSizing = guideLabel.enableAutoSizing;
            label.raycastTarget = false;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(20, 0);
            label.rectTransform.offsetMax = new Vector2(-12, 0);
            label.transform.SetAsLastSibling();
            var data = new SerializedObject(button.GetComponent<MenuHoverBackground>());
            data.FindProperty("focusLabel").objectReferenceValue = label;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetHover(Button button, Graphic background)
        {
            background.enabled = false;
            button.targetGraphic = button.GetComponent<Image>();
            button.transition = Selectable.Transition.None;
            var effect = button.GetComponent<MenuHoverBackground>() ?? button.gameObject.AddComponent<MenuHoverBackground>();
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("background").objectReferenceValue = background;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RawImage GetImage(Transform card, string name, Texture texture, Color color)
        {
            var existing = card.Find(name);
            var image = existing != null ? existing.GetComponent<RawImage>() :
                new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(card, false);
            image.texture = texture;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
