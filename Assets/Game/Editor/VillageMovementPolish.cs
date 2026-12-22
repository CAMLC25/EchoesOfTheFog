using System;
using System.Linq;
using EchoesOfTheFog.Core;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace EchoesOfTheFog.Editor
{
    public static class VillageMovementPolish
    {
        private const string JumpPath = "Assets/Game/Animations/Player/Jump_new2.fbx";
        private const string ControllerPath = "Assets/Game/Animations/Player/Generated/ElenaRifle.controller";

        [MenuItem("Tools/Echoes of the Fog/Apply Village Movement Polish")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConfigureJump();
            foreach (string path in new[] { GameScenes.Forest, GameScenes.Village })
            {
                ProjectBackups.PreserveAsset(path, "BeforeMovementPolish");
                var scene = EditorSceneManager.OpenScene(path);
                AddHudIcons();
                RoundHud();
                if (path == GameScenes.Village) FixCanal();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureJump()
        {
            ProjectBackups.PreserveAsset(JumpPath, "BeforeMovementPolish");
            ProjectBackups.PreserveAsset(ControllerPath, "BeforeMovementPolish");
            var importer = (ModelImporter)AssetImporter.GetAtPath(JumpPath);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            var takes = importer.defaultClipAnimations;
            var take = takes.FirstOrDefault(item => item.takeName.IndexOf("jump", StringComparison.OrdinalIgnoreCase) >= 0);
            if (take == null) take = takes.OrderByDescending(item => item.lastFrame - item.firstFrame).First();
            take.name = "Jump_new2";
            take.loopTime = false;
            take.lockRootRotation = true;
            take.lockRootPositionXZ = false;
            take.lockRootHeightY = false;
            take.keepOriginalPositionY = false;
            take.heightFromFeet = true;
            importer.clipAnimations = new[] { take };
            importer.SaveAndReimport();
            var clip = AssetDatabase.LoadAllAssetsAtPath(JumpPath).OfType<AnimationClip>().Single(item => item.name == "Jump_new2");
            if (!clip.humanMotion || clip.length <= 0) throw new InvalidOperationException("Jump_new2 must be Humanoid.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var blend = (BlendTree)controller.layers[0].stateMachine.states.Single(item => item.state.name == "AirHold").state.motion;
            var children = blend.children;
            int unarmed = Array.FindIndex(children, item => Mathf.Approximately(item.threshold, 0));
            children[unarmed].motion = clip;
            blend.children = children;
            EditorUtility.SetDirty(blend);
            Debug.Log($"Jump_new2: {take.takeName}, {clip.length:F2}s.");
        }

        private static void RoundHud()
        {
            const string path = "Assets/Game/UI/RoundedHud.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                const int size = 64, radius = 15;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Abs(x + .5f - size / 2f) - (size / 2f - radius));
                    float dy = Mathf.Max(0, Mathf.Abs(y + .5f - size / 2f) - (size / 2f - radius));
                    pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy)));
                }
                texture.SetPixels(pixels);
                texture.Apply();
                System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = new Vector4(16, 16, 16, 16);
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            foreach (var image in UnityEngine.Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (image.name == "Player vitals" || image.name == "Supplies inventory" || image.name == "Pickup feedback" ||
                    image.name == "Interaction card" || image.name == "Interaction prompt" || image.name == "Objective background" ||
                    image.name == "Current objective" || image.name == "Survivor dialogue")
                {
                    image.sprite = sprite;
                    image.type = Image.Type.Sliced;
                }
            }
        }

        private static void AddHudIcons()
        {
            var vitals = GameObject.Find("Player vitals").transform;
            var inventory = GameObject.Find("Supplies inventory").transform;
            if (vitals.Find("Health icon") != null) return;
            var label = vitals.Find("Health").GetComponent<RectTransform>();
            label.anchoredPosition += Vector2.right * 32;
            label.sizeDelta -= Vector2.right * 32;
            var ammo = inventory.Find("Inventory label").GetComponent<RectTransform>();
            ammo.anchoredPosition += Vector2.right * 29;
            ammo.sizeDelta -= Vector2.right * 29;
            var health = IconRoot(vitals, "Health icon", new Vector2(19, -14));
            var red = new Color(.91f, .48f, .42f);
            Mark(health, new Vector2(6, 0), new Vector2(6, 18), red);
            Mark(health, new Vector2(0, -6), new Vector2(18, 6), red);
            var bullet = IconRoot(inventory, "Ammo icon", new Vector2(20, -21));
            var gold = new Color(.93f, .78f, .52f);
            Mark(bullet, new Vector2(0, -5), new Vector2(14, 7), gold);
            Mark(bullet, new Vector2(13, -6), new Vector2(6, 5), gold);
            Mark(bullet, new Vector2(0, -13), new Vector2(13, 2), gold);
            var kit = IconRoot(inventory, "Aid icon", new Vector2(20, -50));
            Mark(kit, new Vector2(0, -1), new Vector2(18, 15), new Color(.48f, .64f, .55f));
            Mark(kit, new Vector2(7, -4), new Vector2(4, 9), Color.white);
            Mark(kit, new Vector2(4, -7), new Vector2(10, 3), Color.white);
        }

        private static RectTransform IconRoot(Transform parent, string name, Vector2 position)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(20, 20);
            return rect;
        }

        private static void Mark(Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var rect = IconRoot(parent, "Shape", position);
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void FixCanal()
        {
            // Keep the traversable banks level near the canal, with a smooth return to the outer hills.
            Flatten("South bank");
            Flatten("North bank");
            var old = GameObject.Find("Continuous canal embankments").transform;
            foreach (Transform child in old) child.gameObject.SetActive(false);
            var perimeter = GameObject.Find("Village perimeter landscape").transform;
            foreach (Transform child in perimeter)
                if (child.name.Contains("Culvert")) child.gameObject.SetActive(false);
            foreach (string name in new[] { "West hillside", "East hillside" })
            {
                var mesh = perimeter.Find(name).GetComponent<MeshFilter>().sharedMesh;
                ProjectBackups.PreserveAsset(AssetDatabase.GetAssetPath(mesh), "BeforeMovementPolish");
                var vertices = mesh.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    float nearCanal = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(13, 27, Mathf.Abs(vertices[i].z - 40)));
                    float atSeam = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(48, 68, Mathf.Abs(vertices[i].x)));
                    vertices[i].y = Mathf.Lerp(vertices[i].y, 0, nearCanal * atSeam);
                }
                mesh.vertices = vertices;
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
            Physics.SyncTransforms();
            GroundVillageTrees();
            var water = GameObject.Find("Canal water - hazardous").GetComponent<Renderer>();
            var material = water.sharedMaterial;
            ProjectBackups.PreserveAsset(AssetDatabase.GetAssetPath(material), "BeforeMovementPolish");
            material.shader = Shader.Find("EchoesOfTheFog/Canal Current");
            material.color = new Color(.035f, .10f, .105f);
            EditorUtility.SetDirty(material);
            var edges = GameObject.Find("Level canal walls and outfalls");
            if (edges == null)
            {
                edges = new GameObject("Level canal walls and outfalls");
                var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Village/Village bank stone.mat");
                foreach (float z in new[] { 36f, 44f })
                    Solid(edges.transform, "Canal retaining wall", new Vector3(0, -.81f, z), new Vector3(97, 1.66f, .2f), stone);
                foreach (int direction in new[] { -1, 1 })
                {
                    Solid(edges.transform, "Outfall headwall", new Vector3(direction * 47.2f, -.55f, 40), new Vector3(2.5f, 2.9f, 8.25f), stone);
                    Solid(edges.transform, "Outfall apron", new Vector3(direction * 50, -.23f, 40), new Vector3(8, .46f, 30), stone);
                }
                foreach (float x in new[] { -7f, 7f })
                {
                    var sign = new GameObject("Deep water warning").AddComponent<TextMeshPro>();
                    sign.transform.SetParent(edges.transform);
                    sign.transform.position = new Vector3(x, 1.18f, 35.24f);
                    sign.font = MainMenuTypography.GetFontAsset();
                    sign.fontSize = 2.8f;
                    sign.alignment = TextAlignmentOptions.Center;
                    sign.rectTransform.sizeDelta = new Vector2(2.65f, .75f);
                    sign.color = new Color(1, .85f, .52f);
                    sign.text = "NGUY HIỂM\nDÒNG XIẾT";
                    Solid(edges.transform, "Warning plate", new Vector3(x, 1.2f, 35.34f), new Vector3(2.05f, .71f, .1f), stone);
                    Solid(edges.transform, "Warning post", new Vector3(x, .53f, 35.34f), new Vector3(.14f, 1.08f, .14f), stone);
                }
            }
            foreach (var sign in edges.GetComponentsInChildren<TextMeshPro>())
                sign.transform.position = new Vector3(sign.transform.position.x, sign.transform.position.y, 35.24f);
            RebakeNavigation();
        }

        private static void GroundVillageTrees()
        {
            var banks = new[] { GameObject.Find("South bank").GetComponent<MeshCollider>(), GameObject.Find("North bank").GetComponent<MeshCollider>() };
            var trees = UnityEngine.Object.FindObjectsByType<Tree>(FindObjectsSortMode.None);
            foreach (var tree in trees)
            {
                var root = tree.transform;
                if (Mathf.Abs(root.position.x) < 29 || Mathf.Abs(root.position.z - 40) > 28) continue;
                var renderer = root.GetComponentInChildren<MeshRenderer>();
                if (renderer == null) continue;
                Ray ray = new Ray(new Vector3(root.position.x, 8, root.position.z), Vector3.down);
                foreach (var bank in banks)
                {
                    if (!bank.Raycast(ray, out var hit, 12)) continue;
                    root.position += Vector3.up * (hit.point.y - renderer.bounds.min.y - .035f);
                    break;
                }
            }

            foreach (var collider in UnityEngine.Object.FindObjectsByType<CapsuleCollider>(FindObjectsSortMode.None))
            {
                if (collider.name != "Trunk collision" || Mathf.Abs(collider.transform.position.z - 40) > 28) continue;
                var root = collider.transform;
                var ray = new Ray(new Vector3(root.position.x, 8, root.position.z), Vector3.down);
                foreach (var bank in banks)
                {
                    if (!bank.Raycast(ray, out var hit, 12)) continue;
                    root.position += Vector3.up * (hit.point.y + collider.bounds.extents.y - collider.bounds.center.y);
                    break;
                }
            }
        }

        private static void Flatten(string name)
        {
            var filter = GameObject.Find(name).GetComponent<MeshFilter>();
            var mesh = filter.sharedMesh;
            ProjectBackups.PreserveAsset(AssetDatabase.GetAssetPath(mesh), "BeforeMovementPolish");
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                float distance = Mathf.Abs(vertices[i].z - 40);
                float outerHill = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(13, 27, distance));
                float slope = Mathf.SmoothStep(0, 2.8f, Mathf.InverseLerp(30, 46, Mathf.Abs(vertices[i].x)));
                vertices[i].y = slope * outerHill;
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var collision = filter.GetComponent<MeshCollider>();
            collision.sharedMesh = null;
            collision.sharedMesh = mesh;
        }

        private static void Solid(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.position = position;
            item.transform.localScale = size;
            item.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
        }

        internal static void RebakeNavigation()
        {
            var route = UnityEngine.Object.FindFirstObjectByType<EchoesOfTheFog.Mission.VillageRoute>();
            var gate = GameObject.Find("Quarantine checkpoint").GetComponent<BoxCollider>();
            var surface = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();
            var original = surface.navMeshData;
            ProjectBackups.PreserveAsset(AssetDatabase.GetAssetPath(original), "BeforeMovementPolish");
            gate.enabled = route.bridgeBlocker.enabled = false;
            Physics.SyncTransforms();
            surface.RemoveData();
            surface.BuildNavMesh();
            var generated = surface.navMeshData;
            surface.RemoveData();
            EditorUtility.CopySerialized(generated, original);
            surface.navMeshData = original;
            surface.AddData();
            UnityEngine.Object.DestroyImmediate(generated);
            EditorUtility.SetDirty(original);
            gate.enabled = route.bridgeBlocker.enabled = true;
        }
    }
}
