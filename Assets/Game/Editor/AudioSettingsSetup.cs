using System;
using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EchoesOfTheFog.Editor
{
    public static class AudioSettingsSetup
    {
        private const string Root = "Assets/Game/Audio";
        private const string Backup = "BeforeAudioSettings";
        private static readonly Color Accent = new Color(.64f, .83f, .76f);

        public static void ApplyStyle()
        {
            foreach (string path in new[] { GameScenes.MainMenu, GameScenes.Forest, GameScenes.Village })
            {
                ProjectBackups.PreserveAsset(path, "BeforeAudioPanelStyle");
                var scene = EditorSceneManager.OpenScene(path);
                BuildPanel(path == GameScenes.MainMenu, GameObject.Find("UI sounds").GetComponent<AudioSource>());
                if (path == GameScenes.MainMenu) StyleResetLabels();
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static void StyleResetLabels()
        {
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            var data = new SerializedObject(menu);
            var panel = (GameObject)data.FindProperty("resetPanel").objectReferenceValue;
            panel.transform.Find("Card/Title").GetComponent<TMP_Text>().text = BlackwoodTitleSetup.ResetGameLabel;
            foreach (string field in new[] { "resetButton", "confirmResetButton" })
            {
                var button = (Button)data.FindProperty(field).objectReferenceValue;
                button.GetComponentInChildren<TMP_Text>(true).text = BlackwoodTitleSetup.ResetGameLabel;
            }
        }

        public static void Apply()
        {
            if (!AssetDatabase.IsValidFolder(Root + "/Music")) AssetDatabase.CreateFolder(Root, "Music");
            var tracks = new[]
            {
                (GameScenes.MainMenu, "Main Menu Music.mp3", .46f),
                (GameScenes.Forest, "Forest Ambient Music.wav", .32f),
                (GameScenes.Village, "Village Ambient Music.mp3", .34f)
            };
            foreach (var (path, file, volume) in tracks)
            {
                string target = Root + "/Music/" + file;
                if (AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/" + file))
                {
                    string error = AssetDatabase.MoveAsset(Root + "/" + file, target);
                    if (error.Length > 0) throw new InvalidOperationException(error);
                }
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(target);
                if (!clip || clip.samples <= 0) throw new InvalidOperationException("Invalid music: " + target);
                ProjectBackups.PreserveAsset(path, Backup);
                var scene = EditorSceneManager.OpenScene(path);
                var audio = GameObject.Find("Game Audio").transform;
                var music = audio.Find(path == GameScenes.MainMenu ? "Title ambience" : "Level music");
                if (!music)
                {
                    music = new GameObject("Level music", typeof(AudioSource)).transform;
                    music.SetParent(audio, false);
                }
                var player = music.GetComponent<AudioSource>();
                player.clip = clip;
                player.loop = player.playOnAwake = true;
                player.volume = volume;
                foreach (var source in audio.GetComponentsInChildren<AudioSource>(true))
                    Route(source, source == player ? AudioChannel.Music :
                        source.name == "UI sounds" ? AudioChannel.Interface : AudioChannel.Ambience);
                BuildPanel(path == GameScenes.MainMenu, audio.Find("UI sounds").GetComponent<AudioSource>());
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"Music configured: {clip.name}, {clip.length:F1}s");
            }

            foreach (string path in new[] { "Player/PlayerCapsule", "Enemies/Runner", "Enemies/Tanker" })
            {
                string prefab = "Assets/Game/Prefabs/" + path + ".prefab";
                ProjectBackups.PreserveAsset(prefab, Backup);
                var root = PrefabUtility.LoadPrefabContents(prefab);
                try
                {
                    foreach (var source in root.GetComponentsInChildren<AudioSource>(true))
                        if (source.name != "Player footsteps" && source.name != "Player action")
                            Route(source, AudioChannel.Effects);
                    PrefabUtility.SaveAsPrefabAsset(root, prefab);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
        }

        private static void BuildPanel(bool title, AudioSource ui)
        {
            MonoBehaviour owner = title ? Object.FindFirstObjectByType<MainMenuController>() : Object.FindFirstObjectByType<ForestGameFlow>();
            var data = new SerializedObject(owner);
            var field = data.FindProperty("audioSettings");
            if (field.objectReferenceValue is AudioSettingsPanel existing)
            {
                var current = new SerializedObject(existing);
                StyleControls((RectTransform)existing.transform.Find("Card"),
                    (Button)current.FindProperty("openButton").objectReferenceValue,
                    (Button)current.FindProperty("backButton").objectReferenceValue, title);
                return;
            }
            var parent = (GameObject)data.FindProperty(title ? "mainPanel" : "pausePanel").objectReferenceValue;
            Transform menu = title ? GameObject.Find("Menu actions").transform : parent.transform.Find("Card");
            var overlay = ForestGameFlowSetup.Panel(parent.transform.parent, "Audio Settings", "ÂM THANH", "");
            overlay.transform.SetAsLastSibling();
            var card = (RectTransform)overlay.transform.Find("Card");
            card.Find("Description").gameObject.SetActive(false);
            var names = new[] { "Âm lượng tổng", "Nhạc nền", "Môi trường", "Hiệu ứng", "Giao diện" };
            var sliders = new Slider[names.Length];
            var values = new TMP_Text[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                float y = RowTop(i);
                var label = ForestGameFlowSetup.Label(card, names[i], names[i], 48, y, 220, 38, 25);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                values[i] = ForestGameFlowSetup.Label(card, "Volume value " + i, "", 600, y, 72, 38, 23);
                sliders[i] = MakeSlider(card, y, (AudioChannel)i);
            }
            var back = ForestGameFlowSetup.Button(card, "AudioBackButton", "TRỞ VỀ", 460);
            var open = ForestGameFlowSetup.Button(menu, "AudioSettingsButton", "ÂM THANH", 420);
            if (title)
            {
                var quit = menu.Find("QuitButton");
                open.transform.SetSiblingIndex(quit.GetSiblingIndex());
                var layout = open.gameObject.AddComponent<LayoutElement>();
                var guide = menu.Find("GuideButton");
                var guideLayout = guide.GetComponent<LayoutElement>();
                layout.preferredHeight = guideLayout && guideLayout.preferredHeight > 0
                    ? guideLayout.preferredHeight : ((RectTransform)guide).sizeDelta.y;
                var block = (RectTransform)menu.parent;
                var status = block.Find("Status") as RectTransform;
                if (status) status.anchoredPosition -= Vector2.up * (layout.preferredHeight + 9);
            }
            else
            {
                string[] buttons = { "ResumeButton", "PauseRestartButton", "AudioSettingsButton", "PauseMenuButton" };
                for (int i = 0; i < buttons.Length; i++)
                {
                    var rect = (RectTransform)menu.Find(buttons[i]);
                    rect.anchoredPosition = new Vector2(100, -200 - i * 65);
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 52);
                }
            }
            StyleControls(card, open, back, title);
            WireSound(open, ui);
            WireSound(back, ui);
            var panel = overlay.AddComponent<AudioSettingsPanel>();
            var settings = new SerializedObject(panel);
            settings.FindProperty("previousPanel").objectReferenceValue = parent;
            settings.FindProperty("openButton").objectReferenceValue = open;
            settings.FindProperty("backButton").objectReferenceValue = back;
            SetArray(settings.FindProperty("sliders"), sliders);
            SetArray(settings.FindProperty("values"), values);
            settings.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(open.onClick, panel.Open);
            field.objectReferenceValue = panel;
            data.ApplyModifiedPropertiesWithoutUndo();
            overlay.SetActive(false);
        }

        private static void StyleControls(RectTransform card, Button open, Button back, bool title)
        {
            const string art = "Assets/Game/ThirdParty/OddfolkUI/Resources/OddfolkUI/";
            var legacy = card.Find("Panel artwork");
            if (legacy) Object.DestroyImmediate(legacy.gameObject);
            var frame = AssetDatabase.LoadAssetAtPath<Texture2D>(art + "Painted/ApprovedDuskPanel.png");
            OddfolkConfirmationPreview.StylePanel(card, frame, false);
            var icon = card.Find("Audio panel icon") as RectTransform;
            if (!icon)
            {
                icon = Rect("Audio panel icon", card, 0, 0, 28, 28);
                icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(.5f, 1);
                icon.anchoredPosition = new Vector2(0, -32);
                var image = icon.gameObject.AddComponent<RawImage>();
                image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(art + "Icons/volume-2.png");
                image.color = Accent;
                image.raycastTarget = false;
            }
            var heading = (RectTransform)card.Find("Title");
            heading.anchoredPosition = new Vector2(30, -62);
            heading.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 54);
            var backRect = (RectTransform)back.transform;
            backRect.anchoredPosition = new Vector2(100, -424);
            backRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 52);
            if (!card.Find("Audio back hint"))
                ForestGameFlowSetup.Label(card, "Audio back hint", "Esc — Trở về", 40, 492, 640, 28, 20);
            ((RectTransform)card.Find("Audio back hint")).anchoredPosition = new Vector2(40, -492);
            var rowLabels = new[] { "Âm lượng tổng", "Nhạc nền", "Môi trường", "Hiệu ứng", "Giao diện" };
            for (int i = 0; i < rowLabels.Length; i++)
            {
                float y = RowTop(i);
                ((RectTransform)card.Find(rowLabels[i])).anchoredPosition = new Vector2(58, -y);
                var slider = (RectTransform)card.Find(((AudioChannel)i).ToString());
                slider.anchoredPosition = new Vector2(278, -y);
                slider.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 288);
                foreach (string name in new[] { "Track", "Fill area", "Handle area" })
                    ((RectTransform)slider.Find(name)).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 288);
                var value = card.Find("Volume value " + i).GetComponent<TMP_Text>();
                value.rectTransform.anchoredPosition = new Vector2(584, -y);
                value.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 78);
                value.alignment = TextAlignmentOptions.MidlineRight;
            }
            OddfolkConfirmationPreview.StyleButton(back, "x");
            if (title) OddfolkConfirmationPreview.RestoreTitleButton(open);
            else
            {
                OddfolkConfirmationPreview.StyleButton(open, "volume-2");
                var description = (RectTransform)open.transform.parent.Find("Description");
                description.anchoredPosition = new Vector2(description.anchoredPosition.x, -140);
                description.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 46);
            }
        }

        private static float RowTop(int row) => 141 + row * 54;

        private static Slider MakeSlider(Transform parent, float y, AudioChannel channel)
        {
            var row = Rect(channel.ToString(), parent, 274, y, 312, 38);
            var hitbox = row.gameObject.AddComponent<Image>();
            hitbox.color = Color.clear;
            var track = Rect("Track", row, 0, 15, 312, 8).gameObject.AddComponent<Image>();
            track.color = new Color(.24f, .32f, .35f);
            track.raycastTarget = false;
            var fillArea = Rect("Fill area", row, 0, 15, 312, 8);
            var fill = Rect("Fill", fillArea, 0, 0, 0, 0).gameObject.AddComponent<Image>();
            fill.rectTransform.pivot = new Vector2(0, .5f);
            fill.rectTransform.anchoredPosition = Vector2.zero;
            fill.color = Accent;
            fill.raycastTarget = false;
            var handleArea = Rect("Handle area", row, 0, 8, 312, 22);
            var handle = Rect("Handle", handleArea, 0, 0, 16, 22).gameObject.AddComponent<Image>();
            handle.rectTransform.pivot = new Vector2(.5f, .5f);
            handle.rectTransform.anchoredPosition = Vector2.zero;
            handle.color = Color.white;
            var slider = row.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.value = 1;
            var colors = slider.colors;
            colors.highlightedColor = colors.selectedColor = Accent;
            slider.colors = colors;
            return slider;
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static void Route(AudioSource source, AudioChannel channel)
        {
            var level = source.GetComponent<AudioSourceLevel>();
            if (!level) level = source.gameObject.AddComponent<AudioSourceLevel>();
            var data = new SerializedObject(level);
            data.FindProperty("channel").enumValueIndex = (int)channel;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray<T>(SerializedProperty property, T[] items) where T : Object
        {
            property.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static void WireSound(Button button, AudioSource source)
        {
            var data = new SerializedObject(button.gameObject.AddComponent<MenuButtonSound>());
            data.FindProperty("source").objectReferenceValue = source;
            data.FindProperty("hover").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/UI/hover.wav");
            data.FindProperty("click").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/UI/click.wav");
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
