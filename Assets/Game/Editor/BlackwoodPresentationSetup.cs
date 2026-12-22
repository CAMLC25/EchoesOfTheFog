using System;
using System.IO;
using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace EchoesOfTheFog.Editor
{
    public static class BlackwoodPresentationSetup
    {
        private const string AnimationRoot = "Assets/Game/Animations/NPC/";
        private static readonly Color Panel = new Color(.045f, .08f, .085f, .98f);
        private static readonly Color Accent = new Color(.71f, .84f, .69f);
        private static readonly Color DarkInk = new Color(.06f, .105f, .105f);

        public static void Apply()
        {
            foreach (string path in new[] { GameScenes.Village, GameScenes.Forest, GameScenes.MainMenu })
            {
                ProjectBackups.PreserveAsset(path, "BeforeBlackwoodPresentation");
                var scene = EditorSceneManager.OpenScene(path);
                if (path == GameScenes.Village)
                {
                    ConfigureSurvivors();
                    EncloseVillage();
                    AlignBridgeDeck();
                }
                if (path == GameScenes.MainMenu) PolishMainMenu();
                else PolishGameMenus();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(GameScenes.Village);
        }

        private static void AlignBridgeDeck()
        {
            var route = UnityEngine.Object.FindFirstObjectByType<VillageRoute>();
            var art = route.bridgePivot.Find("Covered bridge art");
            var deck = route.bridgeFloor.bounds;
            foreach (var filter in art.GetComponentsInChildren<MeshFilter>())
            {
                var probe = filter.gameObject.AddComponent<MeshCollider>();
                probe.sharedMesh = filter.sharedMesh;
                Physics.SyncTransforms();
                bool hitDeck = probe.Raycast(new Ray(deck.center + Vector3.up * 4, Vector3.down), out var hit, 6)
                    && hit.normal.y > .8f;
                UnityEngine.Object.DestroyImmediate(probe);
                if (!hitDeck) continue;
                art.position += Vector3.up * (deck.max.y - hit.point.y);
                Debug.Log($"Aligned bridge surface from {hit.point.y:F2} to {deck.max.y:F2}.");
                return;
            }
            Debug.LogWarning("Bridge art has no central deck surface to align.");
        }

        private static void ConfigureSurvivors()
        {
            var shared = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimationRoot + "VillageSurvivor.controller");
            string[] sharedNames = { "Idle", "Walking", "Running", "HitReaction", "Death" };
            foreach (var npc in UnityEngine.Object.FindObjectsByType<VillageSurvivor>(FindObjectsSortMode.None))
            {
                var animator = npc.GetComponentInChildren<Animator>();
                string model = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(animator.avatar));
                string prefix;
                switch (model)
                {
                    case "Sister_Model": prefix = "Sister/Sister@"; break;
                    case "Villager_Model_01": prefix = "Villager/Villager_Model_01/Villager_Model_01@"; break;
                    case "Villager_Model_02": prefix = "Villager/Villager_Model_02/"; break;
                    default: throw new InvalidOperationException("Unmapped survivor model " + model);
                }
                string output = AnimationRoot + model + ".overrideController";
                var overrides = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(output);
                if (overrides == null)
                {
                    overrides = new AnimatorOverrideController(shared);
                    AssetDatabase.CreateAsset(overrides, output);
                }
                foreach (string name in sharedNames)
                {
                    string path = AnimationRoot + prefix + name + ".fbx";
                    var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    importer.sourceAvatar = animator.avatar;
                    var clip = importer.defaultClipAnimations
                        .OrderByDescending(item => item.lastFrame - item.firstFrame).First();
                    clip.name = model + " " + name;
                    clip.loopTime = name == "Idle" || name == "Walking" || name == "Running";
                    clip.loopPose = name == "Walking" || name == "Running";
                    clip.lockRootRotation = clip.lockRootPositionXZ = clip.lockRootHeightY = true;
                    importer.clipAnimations = new[] { clip };
                    importer.SaveAndReimport();
                    var imported = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                        .Single(item => item.name == clip.name);
                    if (!imported.humanMotion) throw new InvalidOperationException("Invalid survivor animation " + path);
                    var original = shared.animationClips.Single(item => AssetDatabase.GetAssetPath(item) == AnimationRoot + "NPC@" + name + ".fbx");
                    overrides[original] = imported;
                }
                EditorUtility.SetDirty(overrides);
                animator.runtimeAnimatorController = overrides;
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
                Debug.Log("Assigned individual survivor clips: " + model);
            }
        }

        private static void EncloseVillage()
        {
            if (GameObject.Find("Village perimeter landscape") != null) return;
            var group = new GameObject("Village perimeter landscape").transform;
            var ground = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/ForestEntryStudy/Materials/ForestFloor.mat");
            var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Village/Weathered bridge wood.mat");
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Village/Village bank stone.mat");
            if (stone == null)
            {
                stone = new Material(Shader.Find("Standard")) { color = new Color(.23f, .27f, .24f) };
                AssetDatabase.CreateAsset(stone, "Assets/Game/Art/Village/Village bank stone.mat");
            }
            // Continue the land behind the playable banks and close both canal ends with culverts.
            Strip(group, "West hillside", -1, 48, 92, ground, false);
            Strip(group, "East hillside", 1, 48, 92, ground, false);
            Strip(group, "Hills behind the clinic", 1, 114, 155, ground, true);
            Strip(group, "Hills behind the village entrance", -1, 28, 70, ground, true);
            for (int side = -1; side <= 1; side += 2)
            {
                float bank = side < 0 ? 35.85f : 44.15f;
                foreach (float x in new[] { -25.5f, 25.5f })
                {
                    Box(group, "Masonry canal wall", new Vector3(x, -.64f, bank), new Vector3(46, 1.35f, .38f), stone);
                    Box(group, "Canal coping", new Vector3(x, .07f, bank), new Vector3(46, .2f, .55f), stone);
                }
                Box(group, "Culvert headwall", new Vector3(side * 46, .25f, 40), new Vector3(1.4f, 2.2f, 8.8f), stone);
                Box(group, "Culvert opening", new Vector3(side * 45.27f, -.35f, 40), new Vector3(.06f, 1, 4.8f), wood);
                for (int z = -25; z < 112; z += 6)
                {
                    if (z > 32 && z < 47) continue;
                    float x = side * 43;
                    PlaceTree(group, new Vector3(x, 1.95f, z), z * 24);
                }
            }
            for (int x = -42; x <= 42; x += 6)
            {
                PlaceTree(group, new Vector3(x, 0, -26), x * 38);
                PlaceTree(group, new Vector3(x, 0, 113), x * 19);
            }
            var water = GameObject.Find("Canal water - hazardous").GetComponent<Renderer>().sharedMaterial;
            water.color = new Color(.095f, .17f, .14f);
            water.SetFloat("_Glossiness", .38f);
            EditorUtility.SetDirty(water);
            RenderSettings.fogStartDistance = 21;
            RenderSettings.fogEndDistance = 88;
        }

        private static void Strip(Transform group, string name, int sign, float start, float end, Material material, bool rotate)
        {
            const int columns = 19, rows = 20;
            var vertices = new Vector3[columns * rows];
            var uv = new Vector2[vertices.Length];
            var colors = new Color[vertices.Length];
            var indices = new int[(columns - 1) * (rows - 1) * 6];
            int index = 0;
            for (int j = 0; j < rows; j++)
            for (int i = 0; i < columns; i++)
            {
                float t = i / (float)(columns - 1);
                float across = Mathf.Lerp(start, end, t) * sign;
                float along = rotate ? -93 + 186f * j / (rows - 1) : -70 + 224f * j / (rows - 1);
                float baseY = rotate ? 0 : 2.8f;
                float y = baseY - .08f + Mathf.SmoothStep(0, 1, t * 1.5f) * (4 + Mathf.PerlinNoise(along * .065f, i * .12f) * 12);
                int v = j * columns + i;
                vertices[v] = rotate ? new Vector3(along, y, across) : new Vector3(across, y, along);
                uv[v] = new Vector2(vertices[v].x, vertices[v].z);
                colors[v] = Color.black;
                if (i == columns - 1 || j == rows - 1) continue;
                bool forward = (sign > 0) != rotate;
                indices[index++] = v; indices[index++] = v + (forward ? columns : 1); indices[index++] = v + (forward ? 1 : columns);
                indices[index++] = v + 1; indices[index++] = v + (forward ? columns : columns + 1); indices[index++] = v + (forward ? columns + 1 : columns);
            }
            var mesh = new Mesh { vertices = vertices, uv = uv, colors = colors, triangles = indices };
            mesh.RecalculateNormals(); mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh, "Assets/Game/Art/Village/" + name + ".asset");
            var hills = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            hills.transform.SetParent(group);
            hills.GetComponent<MeshFilter>().sharedMesh = mesh;
            hills.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void PlaceTree(Transform group, Vector3 position, float yaw)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Environment/Tree/TreeCreator_Small_B.prefab");
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(source, group);
            tree.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0));
            tree.transform.localScale = Vector3.one;
            var renderer = tree.GetComponentInChildren<MeshRenderer>();
            tree.transform.localScale *= 15 / renderer.bounds.size.y;
            var bounds = renderer.bounds;
            tree.transform.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        private static void Box(Transform group, string name, Vector3 position, Vector3 size, Material material)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = name;
            item.transform.SetParent(group);
            item.transform.position = position;
            item.transform.localScale = size;
            item.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
        }

        private static void PolishGameMenus()
        {
            var flow = UnityEngine.Object.FindFirstObjectByType<ForestGameFlow>();
            foreach (string menu in new[] { "Pause", "Game Over" })
            {
                var card = flow.transform.Find(menu + "/Card");
                card.GetComponent<Image>().color = Panel;
                var title = card.Find("Title").GetComponent<TMP_Text>();
                title.color = menu == "Pause" ? Accent : new Color(.93f, .69f, .61f);
                title.fontStyle = FontStyles.Bold;
                var description = card.Find("Description").GetComponent<TMP_Text>();
                description.text = menu == "Pause" ? "Tiếp tục từ vị trí hiện tại hoặc chơi lại màn này." : "Chơi lại từ đầu màn hoặc trở về menu chính.";
                foreach (var button in card.GetComponentsInChildren<Button>(true))
                    StyleButton(button, button.name == "ResumeButton" || button.name == "RetryButton");
                if (card.Find("Card accent") != null) continue;
                var rule = new GameObject("Card accent", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                rule.SetParent(card, false);
                rule.anchorMin = new Vector2(0, 1); rule.anchorMax = Vector2.one;
                rule.pivot = new Vector2(.5f, 1); rule.anchoredPosition = Vector2.zero; rule.sizeDelta = new Vector2(0, 4);
                rule.GetComponent<Image>().color = title.color;
                rule.GetComponent<Image>().raycastTarget = false;
            }
        }

        private static void PolishMainMenu()
        {
            var controller = UnityEngine.Object.FindFirstObjectByType<MainMenuController>();
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            // The bottom credit overlaps the third button in shorter Game Views.
            var footer = canvas.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(label => label.name == "Footer");
            if (footer != null) footer.gameObject.SetActive(false);
            var buttons = canvas.GetComponentsInChildren<Button>(true);
            foreach (var button in buttons) StyleButton(button, button.name == "StartButton" || button.name == "ContinueStoryButton");
            var guide = buttons.Single(item => item.name == "GuideButton");
            if (guide.transform.parent.Find("QuitButton") == null)
            {
                var quit = UnityEngine.Object.Instantiate(guide, guide.transform.parent);
                quit.name = "QuitButton";
                var rect = quit.GetComponent<RectTransform>();
                rect.anchoredPosition += Vector2.down * 74;
                quit.GetComponentInChildren<TMP_Text>().text = "THOÁT";
                UnityEventTools.AddPersistentListener(quit.onClick, controller.QuitGame);
                StyleButton(quit, false);
            }
        }

        private static void StyleButton(Button button, bool primary)
        {
            var image = (Image)button.targetGraphic;
            image.color = Color.white;
            var colors = button.colors;
            colors.normalColor = primary ? Accent : new Color(.18f, .27f, .27f);
            colors.highlightedColor = primary ? new Color(.82f, .94f, .8f) : new Color(.28f, .4f, .37f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = primary ? new Color(.56f, .7f, .55f) : new Color(.13f, .21f, .21f);
            button.colors = colors;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.color = primary ? DarkInk : new Color(.91f, .94f, .89f);
            label.fontStyle = FontStyles.Bold;
        }
    }
}
