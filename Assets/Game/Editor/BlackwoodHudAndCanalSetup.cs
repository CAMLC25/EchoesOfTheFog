using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Player;
using EchoesOfTheFog.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace EchoesOfTheFog.Editor
{
    public static class BlackwoodHudAndCanalSetup
    {
        private static readonly Color Ink = new Color(.045f, .075f, .08f, .94f);
        private static readonly Color Paper = new Color(.94f, .96f, .91f);
        private static readonly Color Sage = new Color(.65f, .79f, .67f);

        public static void Apply()
        {
            foreach (string path in new[] { GameScenes.Forest, GameScenes.Village, GameScenes.MainMenu })
            {
                var scene = EditorSceneManager.OpenScene(path);
                foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (canvas.renderMode == RenderMode.WorldSpace || !canvas.TryGetComponent<CanvasScaler>(out var scaler)) continue;
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920, 1080);
                    scaler.matchWidthOrHeight = 1;
                }
                if (path == GameScenes.Village) CloseCanalEdges();
                if (path != GameScenes.MainMenu) StyleGameplay();
                else StyleTitle();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        internal static void StyleGameplay()
        {
            var hud = UnityEngine.Object.FindFirstObjectByType<PlayerSuppliesHUD>();
            var legacy = hud.supplies.GetComponent<PlayerPrototypeHUD>();
            legacy.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(legacy);
            var root = hud.transform;
            var rect = hud.inventoryPanel.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(350, 96);
            rect.anchoredPosition = new Vector2(-28, 28);
            rect.GetComponent<Image>().color = Ink;
            rect.GetComponent<Image>().raycastTarget = false;
            var inventory = hud.inventoryLabel.rectTransform;
            inventory.sizeDelta = new Vector2(318, 75);
            inventory.anchoredPosition = new Vector2(18, -8);
            hud.inventoryLabel.alignment = TextAlignmentOptions.MidlineLeft;
            hud.inventoryLabel.fontSize = 24;
            if (root.Find("Player vitals") == null)
            {
                var vitals = Rect("Player vitals", root, new Vector2(0, 1), new Vector2(28, -28), new Vector2(294, 116));
                Paint(vitals, Ink);
                var health = Label("Health", vitals, new Vector2(0, 1), new Vector2(18, -10), new Vector2(258, 28), 23);
                var energy = Label("Stamina", vitals, new Vector2(0, 1), new Vector2(18, -63), new Vector2(258, 25), 20);
                var healthFill = Bar(vitals, 43, new Color(.74f, .35f, .31f));
                var staminaFill = Bar(vitals, 93, Sage);
                var reticle = Label("Reticle", root, new Vector2(.5f, .5f), Vector2.zero, new Vector2(32, 32), 20);
                reticle.alignment = TextAlignmentOptions.Center;
                reticle.text = "+";
                var card = Rect("Pickup feedback", root, new Vector2(.5f, 0), new Vector2(0, 147), new Vector2(560, 44));
                Paint(card, Ink);
                var fade = card.gameObject.AddComponent<CanvasGroup>();
                fade.alpha = 0;
                fade.blocksRaycasts = fade.interactable = false;
                var feedback = hud.feedbackLabel.rectTransform;
                feedback.SetParent(card, false);
                feedback.anchorMin = Vector2.zero;
                feedback.anchorMax = Vector2.one;
                feedback.offsetMin = new Vector2(14, 0);
                feedback.offsetMax = new Vector2(-14, 0);
                hud.feedbackLabel.fontSize = 23;
                hud.feedbackLabel.alignment = TextAlignmentOptions.Center;
                var data = new SerializedObject(hud);
                Set(data, "vitalsPanel", vitals.gameObject);
                Set(data, "healthText", health);
                Set(data, "staminaText", energy);
                Set(data, "healthBar", healthFill);
                Set(data, "staminaBar", staminaFill);
                Set(data, "reticle", reticle);
                Set(data, "feedbackCard", fade);
                data.ApplyModifiedPropertiesWithoutUndo();
            }

            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.name.ToLowerInvariant().Contains("objective")) continue;
                foreach (var label in canvas.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (label.name == "LÀNG BLACKWOOD" || label.name == "Objective heading") label.color = Sage;
                    if (label.name == "Interaction label" || label.name == "Interaction text") label.fontSize = 24;
                }
                var background = canvas.transform.Find("Objective background");
                if (background != null) background.GetComponent<Image>().color = Ink;
            }
            var route = UnityEngine.Object.FindFirstObjectByType<EchoesOfTheFog.Mission.VillageRoute>();
            if (route != null)
            {
                var message = route.interactionLabel.rectTransform;
                if (message.parent.name != "Interaction card")
                {
                    var card = Rect("Interaction card", message.parent, new Vector2(.5f, 0), new Vector2(0, 70), new Vector2(560, 54));
                    Paint(card, Ink);
                    message.SetParent(card, false);
                    message.anchorMin = Vector2.zero;
                    message.anchorMax = Vector2.one;
                    message.offsetMin = new Vector2(14, 0);
                    message.offsetMax = new Vector2(-14, 0);
                    route.interactionLabel.fontSize = 24;
                    route.interactionPanel = card.gameObject;
                }
            }
            var flow = UnityEngine.Object.FindFirstObjectByType<ForestGameFlow>();
            foreach (string menu in new[] { "Pause", "Game Over" })
            {
                var card = flow.transform.Find(menu + "/Card");
                card.GetComponent<Image>().color = Ink;
                foreach (var button in card.GetComponentsInChildren<Button>(true))
                {
                    var caption = button.GetComponentInChildren<TMP_Text>();
                    caption.fontSize = 24;
                    caption.characterSpacing = 1.4f;
                }
            }
        }

        private static void StyleTitle()
        {
            var controller = UnityEngine.Object.FindFirstObjectByType<MainMenuController>();
            foreach (var button in Resources.FindObjectsOfTypeAll<Button>().Where(item => item.gameObject.scene == controller.gameObject.scene))
            {
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.characterSpacing = 1.2f;
            }
        }

        private static void CloseCanalEdges()
        {
            var existing = GameObject.Find("Continuous canal embankments");
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Village/Village bank stone.mat");
            if (existing != null)
            {
                AddCulvertFoundations(existing.transform, stone);
                foreach (string name in new[] { "West canal earth closure", "East canal earth closure" })
                {
                    var filter = existing.transform.Find(name).GetComponent<MeshFilter>();
                    var mesh = filter.sharedMesh;
                    mesh.normals = mesh.vertices.Select(_ => Vector3.up).ToArray();
                    mesh.RecalculateTangents();
                    EditorUtility.SetDirty(mesh);
                }
                return;
            }
            var group = new GameObject("Continuous canal embankments").transform;
            var surface = GameObject.Find("South bank").GetComponent<MeshRenderer>().sharedMaterial;
            foreach (var bank in new[] { (name: "South bank", edge: 36f), (name: "North bank", edge: 44f) })
            {
                var filter = GameObject.Find(bank.name).GetComponent<MeshFilter>();
                var vertices = filter.sharedMesh.vertices.Select(filter.transform.TransformPoint)
                    .Where(v => Mathf.Abs(v.z - bank.edge) < .03f).OrderBy(v => v.x).ToArray();
                var strip = new Vector3[vertices.Length * 2];
                for (int i = 0; i < vertices.Length; i++)
                {
                    strip[i * 2] = vertices[i] + Vector3.up * .015f;
                    strip[i * 2 + 1] = new Vector3(vertices[i].x, -2.6f, bank.edge);
                }
                SaveStrip(group, bank.name + " retaining face", strip, stone);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                var strip = new Vector3[18];
                for (int i = 0; i < 9; i++)
                {
                    float z = 36 + i;
                    strip[i * 2] = new Vector3(side * 45, -1.15f, z);
                    strip[i * 2 + 1] = new Vector3(side * 52, 4, z);
                }
                SaveStrip(group, side < 0 ? "West canal earth closure" : "East canal earth closure", strip, surface);
            }
            AddCulvertFoundations(group, stone);
        }

        private static void AddCulvertFoundations(Transform group, Material material)
        {
            if (group.Find("West culvert foundation") != null) return;
            foreach (float side in new[] { -1f, 1f })
            {
                var foundation = GameObject.CreatePrimitive(PrimitiveType.Cube);
                foundation.name = side < 0 ? "West culvert foundation" : "East culvert foundation";
                foundation.transform.SetParent(group, false);
                foundation.transform.position = new Vector3(side * 50, -.7f, 40);
                foundation.transform.localScale = new Vector3(7, 6.4f, 9);
                foundation.GetComponent<MeshRenderer>().sharedMaterial = material;
                UnityEngine.Object.DestroyImmediate(foundation.GetComponent<Collider>());
            }
        }

        private static void SaveStrip(Transform group, string name, Vector3[] vertices, Material material)
        {
            var indices = new int[(vertices.Length / 2 - 1) * 12];
            for (int i = 0; i < vertices.Length / 2 - 1; i++)
            {
                int a = i * 2;
                int[] faces = { a, a + 1, a + 2, a + 1, a + 3, a + 2, a + 2, a + 1, a, a + 2, a + 3, a + 1 };
                faces.CopyTo(indices, i * 12);
            }
            var mesh = new Mesh { name = name, vertices = vertices, triangles = indices,
                uv = vertices.Select(v => new Vector2(v.x + v.z, v.y + v.z)).ToArray(),
                colors = vertices.Select(_ => Color.black).ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh, "Assets/Game/Art/Village/" + name + ".asset");
            var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(group, false);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            item.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Image Bar(Transform parent, float y, Color color)
        {
            var track = Rect("Track", parent, new Vector2(0, 1), new Vector2(18, -y), new Vector2(258, 5));
            Paint(track, new Color(.23f, .29f, .29f));
            var fill = Rect("Fill", track, Vector2.zero, Vector2.zero, Vector2.zero);
            fill.anchorMax = Vector2.one;
            return Paint(fill, color);
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            return rect;
        }

        private static TMP_Text Label(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize)
        {
            var label = Rect(name, parent, anchor, offset, size).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = MainMenuTypography.GetFontAsset();
            label.fontSize = fontSize;
            label.color = Paper;
            label.raycastTarget = false;
            return label;
        }

        private static Image Paint(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Set(SerializedObject target, string name, Object value) =>
            target.FindProperty(name).objectReferenceValue = value;
    }
}
