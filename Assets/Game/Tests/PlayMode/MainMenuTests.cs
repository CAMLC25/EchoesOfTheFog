#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Enemy;
using EchoesOfTheFog.Player;
using EchoesOfTheFog.UI;
using TMPro;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EchoesOfTheFog.Tests
{
    public sealed class MainMenuTests : InputTestFixture
    {
        private Keyboard keyboard;
        private Mouse mouse;
        private MainMenuController menu;
        private int savedProgress;
        private string savedEntry;

        [SetUp]
        public void SaveCampaignPreferences() => ForestGameFlowTests.SaveCampaignPreferences(out savedProgress, out savedEntry);

        [Test]
        public void CampaignProgressCanRetryWhenSaveWriteFails()
        {
            string path = CampaignProgress.TestSavePath;
            CampaignProgress.Complete(1);
            Directory.CreateDirectory(path + ".tmp");
            try
            {
                Assert.That(CampaignProgress.Complete(2), Is.False);
                Assert.That(CampaignProgress.CompletedLevels, Is.EqualTo(2));
                Assert.That(File.ReadAllText(path), Does.Contain("\"completedLevels\": 1"));
            }
            finally
            {
                Directory.Delete(path + ".tmp");
            }
            Assert.That(CampaignProgress.Complete(2), Is.True);
            Assert.That(File.ReadAllText(path), Does.Contain("\"completedLevels\": 2"));
        }

        [Test]
        public void CampaignProgressRecoversLegacyProgressFromMalformedJson()
        {
            string path = CampaignProgress.TestSavePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "{");
            Assert.That(CampaignProgress.CompletedLevels, Is.Zero);
            PlayerPrefs.SetInt("Echoes.Campaign.Completed", 1);
            Assert.That(CampaignProgress.CompletedLevels, Is.EqualTo(1));
            Assert.That(File.ReadAllText(path), Does.Contain("\"completedLevels\": 1"));
        }

        private IEnumerator OpenMenu()
        {
            keyboard = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(GameScenes.MainMenu, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            menu = Object.FindFirstObjectByType<MainMenuController>(); Assert.That(menu, Is.Not.Null);
            Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None)); Assert.That(Cursor.visible, Is.True);
        }
        private static Button FindButton(string name) => Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(button => button.name == name);
        private IEnumerator Click(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var rect = button.GetComponent<RectTransform>();
            Set(mouse.position, RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)));
            yield return null; Press(mouse.leftButton); yield return null; Release(mouse.leftButton); yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator AudioSettingsAdjustMusicIndependentlyAndCarryIntoPause()
        {
            yield return OpenMenu();
            float original = GameAudioLevels.Get(AudioChannel.Music);
            float originalMaster = GameAudioLevels.Get(AudioChannel.Master);
            try
            {
                GameAudioLevels.Set(AudioChannel.Music, 1);
                var titleMusic = GameObject.Find("Title ambience").GetComponent<AudioSource>();
                var ui = GameObject.Find("UI sounds").GetComponent<AudioSource>();
                float uiVolume = ui.volume;
                Assert.That(titleMusic.clip.name, Is.EqualTo("Main Menu Music"));
                yield return Click(FindButton("AudioSettingsButton"));
                var panel = Object.FindFirstObjectByType<AudioSettingsPanel>();
                Assert.That(panel, Is.Not.Null);
                var sliders = panel.GetComponentsInChildren<Slider>();
                Assert.That(sliders.Length, Is.EqualTo(5));
                sliders.Single(slider => slider.name == "Music").value = .4f;
                sliders.Single(slider => slider.name == "Master").value = .7f;
                Assert.That(AudioListener.volume, Is.EqualTo(.7f).Within(.001f));
                Assert.That(titleMusic.volume, Is.EqualTo(.46f * .4f).Within(.001f));
                Assert.That(ui.volume, Is.EqualTo(uiVolume));
                yield return Capture("Audio_Settings", 1280, 720);
                yield return Click(FindButton("AudioBackButton"));
                Assert.That(PlayerPrefs.GetFloat("Audio.Music"), Is.EqualTo(.4f).Within(.001f));
                Assert.That(panel.IsOpen, Is.False);

                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(GameScenes.Forest, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                var forestMusic = GameObject.Find("Level music").GetComponent<AudioSource>();
                Assert.That(forestMusic.clip.name, Is.EqualTo("Forest Ambient Music"));
                Assert.That(forestMusic.volume, Is.EqualTo(.32f * .4f).Within(.001f));
                var flow = Object.FindFirstObjectByType<ForestGameFlow>();
                flow.TogglePause();
                yield return Click(FindButton("AudioSettingsButton"));
                Assert.That(Object.FindFirstObjectByType<AudioSettingsPanel>().IsOpen, Is.True);
                flow.TogglePause();
                Assert.That(flow.State, Is.EqualTo(ForestPlayState.Paused));
                Assert.That(Object.FindFirstObjectByType<AudioSettingsPanel>(), Is.Null);
                flow.Resume();
            }
            finally
            {
                GameAudioLevels.Set(AudioChannel.Music, original);
                GameAudioLevels.Set(AudioChannel.Master, originalMaster);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator CheckpointMenuReflectsCampaignProgress()
        {
            const string key = "Echoes.Campaign.Completed";
            int original = PlayerPrefs.GetInt(key, -1);
            try
            {
                PlayerPrefs.SetInt(key, 1);
                PlayerPrefs.SetString("Echoes.Campaign.VillageEntry", "{\"health\":75,\"loaded\":29}");
                yield return OpenMenu();
                Assert.That(File.Exists(CampaignProgress.TestSavePath), Is.True);
                Assert.That(File.ReadAllText(CampaignProgress.TestSavePath), Does.Contain("\"health\": 75").And.Contain("\"loaded\": 29"));
                Assert.That(PlayerPrefs.HasKey(key), Is.False);
                var checkpoint = FindButton("CheckpointButton");
                Assert.That(checkpoint.gameObject.activeInHierarchy, Is.True);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(checkpoint.gameObject));
                Assert.That(checkpoint.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("TIẾP TỤC"));
                Assert.That(FindButton("StartButton").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("CHƠI MỚI"));
                yield return Capture("Menu_Continue", 1920, 1080);
                CampaignProgress.Complete(2);
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(GameScenes.MainMenu, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                checkpoint = FindButton("CheckpointButton");
                Assert.That(checkpoint.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("CHƠI LẠI"));
                yield return Capture("Menu_Completed", 1360, 552);
                yield return Click(checkpoint);
                float deadline = Time.realtimeSinceStartup + 8;
                while (SceneManager.GetActiveScene().path != GameScenes.Village && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameScenes.Village));
            }
            finally
            {
                if (original < 0) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetInt(key, original);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator ResetProgressRequiresConfirmationAndRestoresFirstLaunchMenu()
        {
            const string key = "Echoes.Campaign.Completed";
            int original = PlayerPrefs.GetInt(key, -1);
            try
            {
                PlayerPrefs.SetInt(key, 2);
                yield return OpenMenu();
                yield return Click(FindButton("GuideButton"));
                yield return Click(FindButton("ResetProgressButton"));
                Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("CancelResetButton"));
                var cancel = FindButton("CancelResetButton");
                var brush = cancel.transform.Find("Oddfolk selection brush").GetComponent<RawImage>();
                for (int edge = 0; edge < 4; edge++)
                {
                    var border = cancel.transform.Find("Oddfolk button border " + edge).GetComponent<RawImage>();
                    Assert.That(border.isActiveAndEnabled, Is.True);
                    Assert.That(border.raycastTarget, Is.False);
                }
                Assert.That(brush.enabled, Is.False);
                yield return Capture("Guide_ResetConfirmation", 1360, 552);
                var pointer = new PointerEventData(EventSystem.current);
                yield return Capture("Guide_ResetHover", 1360, 552, () =>
                {
                    ExecuteEvents.Execute(cancel.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
                    Assert.That(brush.enabled, Is.True);
                });
                ExecuteEvents.Execute(cancel.gameObject, pointer, ExecuteEvents.pointerExitHandler);
                Assert.That(brush.enabled, Is.False);
                yield return Click(cancel);
                Assert.That(CampaignProgress.CompletedLevels, Is.EqualTo(2));
                Assert.That(menu.GuideVisible, Is.True);
                yield return Click(FindButton("ResetProgressButton"));
                yield return Click(FindButton("ConfirmResetButton"));
                Assert.That(PlayerPrefs.HasKey(key), Is.False);
                Assert.That(File.Exists(CampaignProgress.TestSavePath), Is.False);
                Assert.That(FindButton("CheckpointButton").gameObject.activeSelf, Is.False);
                Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("StartButton"));
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(GameScenes.MainMenu, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                Assert.That(FindButton("CheckpointButton").gameObject.activeSelf, Is.False);
                Assert.That(FindButton("ResetProgressButton").interactable, Is.False);
            }
            finally
            {
                if (original < 0) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetInt(key, original);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator GuideOpensByMouseClosesByEscapeAndBackButton()
        {
            yield return OpenMenu();
            Assert.That(Object.FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None), Is.Empty);
            yield return Capture("Menu_1920x1080", 1920, 1080);
            yield return Capture("Menu_4x3", 1280, 960);
            yield return Capture("Menu_Window_1360x552", 1360, 552);
            var guide = FindButton("GuideButton");
            var hover = guide.transform.Find("Title hover").GetComponent<RawImage>();
            Assert.That(hover.enabled, Is.False);
            var rect = guide.GetComponent<RectTransform>();
            Set(mouse.position, RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)));
            yield return null;
            Assert.That(hover.enabled, Is.True);
            Set(mouse.position, Vector2.zero);
            yield return null;
            Assert.That(hover.enabled, Is.False);
            var audio = FindButton("AudioSettingsButton");
            var audioLabel = audio.GetComponentInChildren<TMP_Text>();
            var guideLabel = guide.GetComponentInChildren<TMP_Text>();
            Assert.That(audioLabel.font, Is.SameAs(guideLabel.font));
            Assert.That(audioLabel.fontSize, Is.EqualTo(guideLabel.fontSize));
            Assert.That(audioLabel.characterSpacing, Is.EqualTo(guideLabel.characterSpacing));
            var audioHover = audio.transform.Find("Title hover").GetComponent<RawImage>();
            var audioRect = (RectTransform)audio.transform;
            Set(mouse.position, RectTransformUtility.WorldToScreenPoint(null, audioRect.TransformPoint(audioRect.rect.center)));
            yield return null;
            Assert.That(audioHover.enabled, Is.True);
            Assert.That(hover.enabled, Is.False);
            Set(mouse.position, Vector2.zero);
            yield return null;
            Assert.That(audioHover.enabled, Is.False);
            var pointer = new PointerEventData(EventSystem.current);
            yield return Capture("Menu_Hover", 1360, 552,
                () => ExecuteEvents.Execute(guide.gameObject, pointer, ExecuteEvents.pointerEnterHandler));
            ExecuteEvents.Execute(guide.gameObject, pointer, ExecuteEvents.pointerExitHandler);
            yield return Click(FindButton("GuideButton"));
            Assert.That(menu.GuideVisible, Is.True); Assert.That(FindButton("StartButton").gameObject.activeInHierarchy, Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(FindButton("BackButton").gameObject));
            yield return Capture("Guide_1920x1080", 1920, 1080);
            yield return Capture("Guide_Window_1360x552", 1360, 552);
            Press(keyboard.escapeKey); yield return null; Release(keyboard.escapeKey); yield return null;
            Assert.That(menu.GuideVisible, Is.False);
            yield return Click(FindButton("GuideButton")); Assert.That(menu.GuideVisible, Is.True);
            yield return Click(FindButton("BackButton")); Assert.That(menu.GuideVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator KeyboardNavigationCanOpenGuideAndReturn()
        {
            const string key = "Echoes.Campaign.Completed";
            int original = PlayerPrefs.GetInt(key, -1);
            PlayerPrefs.SetInt(key, 0);
            try { yield return OpenMenu(); }
            finally
            {
                if (original < 0) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetInt(key, original);
            }
            Assert.That(FindButton("CheckpointButton").gameObject.activeSelf, Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(FindButton("StartButton").gameObject));
            Press(keyboard.downArrowKey); yield return null; Release(keyboard.downArrowKey); yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(FindButton("GuideButton").gameObject));
            var guide = FindButton("GuideButton");
            Assert.That(guide.GetComponentInChildren<TMP_Text>().fontStyle.HasFlag(FontStyles.Underline), Is.True);
            Assert.That(guide.transform.Find("Title hover").GetComponent<RawImage>().enabled, Is.False);
            Press(keyboard.enterKey); yield return null; Release(keyboard.enterKey); yield return null;
            Assert.That(menu.GuideVisible, Is.True);
            Press(keyboard.enterKey); yield return null; Release(keyboard.enterKey); yield return null;
            Assert.That(menu.GuideVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator StartButtonLoadsForestWithOnePlayerAndUsableControls()
        {
            yield return OpenMenu();
            yield return Click(FindButton("StartButton"));
            Assert.That(menu.StoryVisible, Is.True);
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameScenes.MainMenu));
            Assert.That(Object.FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None), Is.Empty);
            yield return Capture("Story_1920x1080", 1920, 1080);
            yield return Capture("Story_Window_1360x552", 1360, 552);
            yield return Capture("Story_4x3", 1280, 960);
            var panel = (RectTransform)FindButton("ContinueStoryButton").transform.parent;
            var hint = panel.Find("Story cancel hint").GetComponent<TMP_Text>();
            var corners = new Vector3[4];
            hint.rectTransform.GetWorldCorners(corners);
            Assert.That(panel.InverseTransformPoint(corners[0]).y - panel.rect.yMin, Is.GreaterThanOrEqualTo(60f - .01f));
            yield return Click(FindButton("ContinueStoryButton"));
            Assert.That(GameObject.Find("Loading screen")?.GetComponent<Canvas>(), Is.Not.Null);
            float timeout = Time.realtimeSinceStartup + 8;
            while (SceneManager.GetActiveScene().path != GameScenes.Forest && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameScenes.Forest));
            yield return new WaitForSeconds(0.3f);
            Assert.That(Object.FindObjectsByType<MainMenuController>(FindObjectsSortMode.None), Is.Empty);
            var players = Object.FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None);
            Assert.That(players.Length, Is.EqualTo(1)); Assert.That(Object.FindObjectsByType<RunnerBrain>(FindObjectsSortMode.None).Length, Is.EqualTo(0));
            Assert.That(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(listener => listener.enabled), Is.EqualTo(1));
            Assert.That(players[0].GetComponent<PlayerInputReader>().CanControl, Is.True);
            var body = players[0].GetComponent<Rigidbody>(); Vector3 position = body.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); yield return new WaitForSeconds(0.4f);
            Assert.That(Vector3.ProjectOnPlane(body.position - position, Vector3.up).magnitude, Is.GreaterThan(0.5f));
        }

        [UnityTest]
        public IEnumerator StoryCanBeClosedWithEscapeAndBackButton()
        {
            yield return OpenMenu(); yield return Click(FindButton("StartButton"));
            Assert.That(menu.StoryVisible, Is.True);
            Press(keyboard.escapeKey); yield return null; Release(keyboard.escapeKey); yield return null;
            Assert.That(menu.StoryVisible, Is.False); Assert.That(FindButton("StartButton").gameObject.activeInHierarchy, Is.True);
            yield return Click(FindButton("StartButton")); Assert.That(menu.StoryVisible, Is.True);
            var back = FindButton("StoryBackButton");
            Assert.That(back.GetComponentsInChildren<TMP_Text>().Any(label => label.text == "TRỞ VỀ"), Is.True);
            yield return Click(back);
            Assert.That(menu.StoryVisible, Is.False);
            Assert.That(menu.IsStarting, Is.False);
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameScenes.MainMenu));
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(FindButton("StartButton").gameObject));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            ForestGameFlowTests.RestoreCampaignPreferences(savedProgress, savedEntry);
            Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            var current = SceneManager.GetActiveScene();
            if (current.path == GameScenes.MainMenu || current.path == GameScenes.Forest || current.path == GameScenes.Village)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("AfterMainMenuTest"));
                yield return SceneManager.UnloadSceneAsync(current);
            }
        }

        private static IEnumerator Capture(string name, int width, int height, System.Action beforeRender = null)
        {
            var canvas = Object.FindFirstObjectByType<Canvas>(); var scaler = canvas.GetComponent<CanvasScaler>();
            var previousMode = canvas.renderMode; var previousCamera = canvas.worldCamera; float previousPlane = canvas.planeDistance, previousScale = canvas.scaleFactor;
            bool scalerEnabled = scaler.enabled;
            var item = new GameObject("UI capture camera"); var camera = item.AddComponent<Camera>(); camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            var target = new RenderTexture(width, height, 24); target.Create(); camera.targetTexture = target;
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false); var previousActive = RenderTexture.active;
            try
            {
                scaler.enabled = false; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
                canvas.scaleFactor = Mathf.Sqrt((width / 1920f) * (height / 1080f));
                Canvas.ForceUpdateCanvases(); yield return null; yield return null; Canvas.ForceUpdateCanvases();
                Assert.That(canvas.GetComponentsInChildren<Text>(true), Is.Empty, "Menu should no longer contain bitmap Legacy Text.");
                foreach (var label in canvas.GetComponentsInChildren<TMP_Text>().Where(label => label.gameObject.activeInHierarchy))
                {
                    label.ForceMeshUpdate();
                    Assert.That(label.isTextOverflowing, Is.False, $"Text overflows in {name}: {label.name}: {label.text}");
                    if (label.name == "Label" || label.name == "Key") Assert.That(label.textInfo.lineCount, Is.EqualTo(1), "Button/key labels must stay on one line.");
                    foreach (char character in label.text)
                        if (!char.IsWhiteSpace(character)) Assert.That(label.font.HasCharacter(character), Is.True, "Missing Vietnamese glyph: " + character);
                }
                foreach (var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                {
                    var corners = new Vector3[4]; button.GetComponent<RectTransform>().GetWorldCorners(corners);
                    foreach (var corner in corners)
                    {
                        Vector3 point = camera.WorldToViewportPoint(corner);
                        Assert.That(point.x, Is.InRange(0f, 1f), "A menu button is outside the viewport at " + name);
                        Assert.That(point.y, Is.InRange(0f, 1f), "A menu button is outside the viewport at " + name);
                    }
                }
                beforeRender?.Invoke();
                Canvas.ForceUpdateCanvases();
                camera.Render(); RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0); pixels.Apply();
                Directory.CreateDirectory("Logs/MainMenu"); File.WriteAllBytes("Logs/MainMenu/" + name + ".png", pixels.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = previousMode; canvas.worldCamera = previousCamera; canvas.planeDistance = previousPlane; canvas.scaleFactor = previousScale; scaler.enabled = scalerEnabled;
                camera.targetTexture = null; RenderTexture.active = previousActive; target.Release(); Object.Destroy(target); Object.Destroy(pixels); Object.Destroy(item);
                Canvas.ForceUpdateCanvases();
            }
            yield return null;
        }
    }
}
#endif
