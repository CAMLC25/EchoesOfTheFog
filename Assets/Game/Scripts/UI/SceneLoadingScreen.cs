using System.Collections;
using EchoesOfTheFog.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EchoesOfTheFog.UI
{
    internal static class SceneLoadingScreen
    {
        private const float MinimumDisplayTime = 1.2f;

        public static IEnumerator Load(string path, TMP_FontAsset font)
        {
            var screen = new GameObject("Loading screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            screen.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            screen.GetComponent<Canvas>().sortingOrder = 1000;
            var scaler = screen.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            var backdrop = Add<Image>(screen.transform, "Backdrop");
            backdrop.color = new Color(.025f, .035f, .055f);
            backdrop.rectTransform.anchorMin = Vector2.zero;
            backdrop.rectTransform.anchorMax = Vector2.one;
            backdrop.rectTransform.sizeDelta = Vector2.zero;
            string destination = path == GameScenes.Forest ? "BÌA RỪNG BLACKWOOD" :
                path == GameScenes.Village ? "LÀNG BLACKWOOD" : "ECHOES OF THE FOG";
            Label(screen.transform, font, destination, 40, 40, new Color(.92f, .92f, .87f));
            var status = Label(screen.transform, font, "Đang tải…", 24, -102, new Color(.76f, .90f, .89f));
            var track = Add<Image>(screen.transform, "Loading progress");
            track.rectTransform.sizeDelta = new Vector2(420, 5);
            track.rectTransform.anchoredPosition = new Vector2(0, -60);
            track.color = new Color(.16f, .23f, .26f);
            var fill = Add<Image>(track.transform, "Fill");
            fill.color = new Color(.52f, .82f, .74f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.up;
            fill.rectTransform.sizeDelta = Vector2.zero;

            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            float start = Time.realtimeSinceStartup;
            yield return null;
            var operation = SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
            operation.allowSceneActivation = false;
            while (operation.progress < .9f || Time.realtimeSinceStartup - start < MinimumDisplayTime)
            {
                float progress = Mathf.Min(operation.progress / .9f,
                    (Time.realtimeSinceStartup - start) / MinimumDisplayTime);
                fill.rectTransform.anchorMax = new Vector2(progress, 1);
                status.text = $"Đang tải… {Mathf.FloorToInt(progress * 100)}%";
                yield return null;
            }
            operation.allowSceneActivation = true;
        }

        private static T Add<T>(Transform parent, string name) where T : Graphic
        {
            var graphic = new GameObject(name, typeof(RectTransform), typeof(T)).GetComponent<T>();
            graphic.transform.SetParent(parent, false);
            graphic.raycastTarget = false;
            return graphic;
        }

        private static TMP_Text Label(Transform parent, TMP_FontAsset font, string text, float size, float y, Color color)
        {
            var label = Add<TextMeshProUGUI>(parent, text);
            label.font = font;
            label.text = text;
            label.color = color;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(720, 62);
            label.rectTransform.anchoredPosition = new Vector2(0, y);
            return label;
        }
    }
}
