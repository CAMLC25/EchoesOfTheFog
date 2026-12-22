using System;
using System.IO;
using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Enemy;
using EchoesOfTheFog.Interaction;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace EchoesOfTheFog.Editor
{
    public static class VillageFinaleSetup
    {
        public static void AddEscortPatrol()
        {
            ProjectBackups.PreserveAsset(GameScenes.Village, "BeforeEscortPatrol");
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            var departure = UnityEngine.Object.FindFirstObjectByType<VillageDeparture>();
            var settings = new SerializedObject(departure);
            var patrol = settings.FindProperty("escortPatrol");
            if (patrol.objectReferenceValue != null) return;

            var group = new GameObject("Clinic road patrol");
            group.SetActive(false);
            int clinicArea = 1 << NavMesh.GetAreaFromName("Clinic Safe Bank");
            foreach (float side in new[] { -1f, 1f })
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(departure.runnerPrefab.gameObject, group.transform);
                instance.name = side < 0 ? "Clinic road Runner left" : "Clinic road Runner right";
                var brain = new SerializedObject(instance.GetComponent<RunnerBrain>());
                brain.FindProperty("target").objectReferenceValue = departure.route.player.GetComponent<Health>();
                var points = brain.FindProperty("patrolPoints");
                points.arraySize = 2;
                float depth = side < 0 ? 83f : 78f;
                for (int i = 0; i < points.arraySize; i++)
                {
                    var preferred = new Vector3(side * (4 + i * 2), 0, depth + 2 * i);
                    if (!NavMesh.SamplePosition(preferred, out var floor, 2, clinicArea))
                        throw new InvalidOperationException("Missing clinic road NavMesh at " + preferred);
                    var marker = new GameObject(instance.name + " waypoint " + (i + 1)).transform;
                    marker.SetParent(group.transform);
                    marker.position = floor.position;
                    points.GetArrayElementAtIndex(i).objectReferenceValue = marker;
                    if (i == 0) instance.transform.SetPositionAndRotation(floor.position, Quaternion.Euler(0, side * 75, 0));
                }
                brain.ApplyModifiedPropertiesWithoutUndo();
            }
            patrol.objectReferenceValue = group;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
        }

        public static void AddGeneratorTanker()
        {
            ProjectBackups.PreserveAsset(GameScenes.Village, "BeforeGeneratorTanker");
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            if (GameObject.Find("Generator Tanker patrol") != null) return;
            var departure = UnityEngine.Object.FindFirstObjectByType<VillageDeparture>();
            var group = new GameObject("Generator Tanker patrol").transform;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(departure.tankerPrefab.gameObject, group);
            var tanker = instance.GetComponent<RunnerBrain>();
            tanker.name = "Generator Tanker";
            var agent = tanker.GetComponent<NavMeshAgent>();
            int safeArea = NavMesh.GetAreaFromName("Clinic Safe Bank");
            agent.areaMask &= ~(1 << safeArea);
            var points = new[] { new Vector3(-13, 0, 23), new Vector3(-11, 0, 28) };
            var waypoints = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                if (!NavMesh.SamplePosition(points[i], out var floor, 3, agent.areaMask))
                    throw new InvalidOperationException("Missing NavMesh near the generator Tanker patrol.");
                var marker = new GameObject("Waypoint " + (i + 1)).transform;
                marker.SetParent(group, false);
                marker.position = floor.position;
                waypoints[i] = marker;
            }
            tanker.transform.SetPositionAndRotation(waypoints[0].position,
                Quaternion.LookRotation(waypoints[1].position - waypoints[0].position));
            var brain = new SerializedObject(tanker);
            brain.FindProperty("target").objectReferenceValue = departure.route.player.GetComponent<Health>();
            var patrol = brain.FindProperty("patrolPoints");
            patrol.arraySize = waypoints.Length;
            for (int i = 0; i < waypoints.Length; i++) patrol.GetArrayElementAtIndex(i).objectReferenceValue = waypoints[i];
            brain.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
        }

        private const string Destination = "Assets/Game/Art/Vehicles/M3A1 Scout Car";
        private const string ScoutPrefab = "/Prefab/WW2_M3A1_Scout_Car.prefab";

        public static void Apply()
        {
            var scout = AssetDatabase.LoadAssetAtPath<GameObject>(Destination + ScoutPrefab);
            if (!scout) throw new InvalidOperationException("Scout Car prefab missing: " + Destination + ScoutPrefab);
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            if (GameObject.Find("Scout Car boarding point") != null)
            {
                UpdateDriveRoute();
                EditorSceneManager.SaveScene(scene);
                RemoveMapThree();
                return;
            }
            var world = GameObject.Find("Blackwood Village Environment").transform;
            var route = UnityEngine.Object.FindFirstObjectByType<VillageRoute>();
            var flow = UnityEngine.Object.FindFirstObjectByType<ForestGameFlow>();
            var departure = UnityEngine.Object.FindFirstObjectByType<VillageDeparture>();
            var oldCar = world.Find("Prop_Car_A");
            if (oldCar != null) oldCar.gameObject.SetActive(false);

            var vehicle = new GameObject("M3A1 extraction vehicle").transform;
            vehicle.SetParent(world);
            vehicle.position = new Vector3(23, 0, 98);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(scout, vehicle);
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var bounds = BoundsOf(model);
            if (bounds.size.x > bounds.size.z) model.transform.localRotation = Quaternion.Euler(0, 90, 0);
            bounds = BoundsOf(model);
            var front = model.GetComponentsInChildren<Transform>().Where(item => item.name.IndexOf("headlight", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
            if (front.Length > 0 && front.Average(item => item.position.z) < bounds.center.z)
                model.transform.Rotate(0, 180, 0, Space.World);
            model.transform.localScale *= 5.4f / Mathf.Max(bounds.size.x, bounds.size.z);
            bounds = BoundsOf(model);
            model.transform.position += vehicle.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            bounds = BoundsOf(model);
            foreach (var collider in model.GetComponentsInChildren<Collider>()) collider.enabled = false;
            var body = vehicle.gameObject.AddComponent<BoxCollider>();
            body.center = vehicle.InverseTransformPoint(bounds.center);
            body.size = bounds.size;

            departure.name = "Scout Car boarding point";
            departure.transform.position = vehicle.position + new Vector3(-bounds.extents.x - .75f, 0, -.35f);
            departure.route = route;
            departure.flow = flow;
            departure.runnerPrefab = AssetDatabase.LoadAssetAtPath<RunnerBrain>("Assets/Game/Prefabs/Enemies/Runner.prefab");
            departure.vehicle = vehicle;
            departure.clinicDoor = GameObject.Find("Clinic entrance ramp").transform;
            departure.escapeCamera = new GameObject("Blackwood getaway camera").AddComponent<Camera>();
            departure.escapeCamera.depth = 5;
            departure.escapeCamera.enabled = false;
            departure.exit = new GameObject("Beyond the village gate").transform;
            departure.exit.SetParent(world);
            departure.exit.position = new Vector3(vehicle.position.x, .1f, 112.6f);

            foreach (var sign in world.GetComponentsInChildren<TextMeshPro>().Where(item => item.text == "BÃI XE  →"))
                sign.gameObject.SetActive(false);
            var gate = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/ThirdParty/Flooded_Grounds/Prefabs/Buildings/Structures1/Struct_Fence1_Gate_A.prefab"), world);
            gate.name = "Blackwood escape gate";
            bounds = BoundsOf(gate);
            gate.transform.position += new Vector3(vehicle.position.x, 0, 108.5f) - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var collider in gate.GetComponentsInChildren<Collider>()) collider.enabled = false;
            var oldPanel = flow.transform.Find("Village completed");
            if (oldPanel != null) oldPanel.gameObject.SetActive(false);
            departure.victoryPanel = ForestGameFlowSetup.Panel(flow.transform, "Blackwood victory", "ĐÃ THOÁT BLACKWOOD", NarrativeContentSetup.VictoryDescription);
            var menu = ForestGameFlowSetup.Button(departure.victoryPanel.transform.Find("Card"), "VictoryMenuButton", "VỀ MENU", 286);
            NarrativeContentSetup.StyleVictoryDescription(departure.victoryPanel.transform.Find("Card"));
            UnityEventTools.AddPersistentListener(menu.onClick, flow.ReturnToMenu);
            departure.victoryPanel.SetActive(false);
            VillageSurvivorSetup.Set(route, "departure", departure);
            VillageMovementPolish.RebakeNavigation();
            EditorSceneManager.SaveScene(scene);
        }

        private static void UpdateDriveRoute()
        {
            var departure = UnityEngine.Object.FindFirstObjectByType<VillageDeparture>();
            var world = GameObject.Find("Blackwood Village Environment").transform;
            var obsoleteGate = world.Find("Blackwood escape gate");
            if (obsoleteGate != null) obsoleteGate.gameObject.SetActive(false);
            var oldCar = world.Find("Prop_Car_A");
            var renderers = oldCar.GetComponentsInChildren<MeshRenderer>(true);
            oldCar.gameObject.SetActive(true);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            oldCar.gameObject.SetActive(false);
            departure.vehicle.SetPositionAndRotation(new Vector3(bounds.center.x, 0, bounds.center.z), Quaternion.Euler(0, 190, 0));
            var car = departure.vehicle.GetChild(0);
            var rear = car.Find("m3a1_roof");
            if (rear != null)
            {
                var local = departure.vehicle.InverseTransformPoint(rear.position);
                if (local.z > 0) car.RotateAround(departure.vehicle.position, Vector3.up, 180);
            }
            departure.transform.position = departure.vehicle.position + new Vector3(-1.85f, 0, .25f);
            departure.exit.position = new Vector3(0, 0, -13.4f);
            departure.tankerPrefab = BuildTanker();
            StyleTanker();
            VillageMovementPolish.RebakeNavigation();
        }

        private static void StyleTanker()
        {
            const string folder = "Assets/Game/Characters/Tanker/Textures";
            const string modelPath = "Assets/Game/Characters/Tanker/Tanker_Model.fbx";
            const string prefabPath = "Assets/Game/Prefabs/Enemies/Tanker.prefab";
            EnsureFolder(folder);
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            importer.ExtractTextures(folder);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var textures = AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
                .Select(id => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(id))).ToArray();
            var embedded = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Texture2D>();
            textures = textures.Concat(embedded).ToArray();
            Debug.Log("Tanker textures: " + string.Join(", ", textures.Select(item => item.name)));
            var albedo = textures.FirstOrDefault(item => item.name.IndexOf("diffuse", StringComparison.OrdinalIgnoreCase) >= 0 ||
                item.name.IndexOf("albedo", StringComparison.OrdinalIgnoreCase) >= 0 || item.name.IndexOf("basecolor", StringComparison.OrdinalIgnoreCase) >= 0);
            var normal = textures.FirstOrDefault(item => item.name.IndexOf("normal", StringComparison.OrdinalIgnoreCase) >= 0);
            if (normal != null && AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(normal)) is TextureImporter textureImporter && textureImporter.textureType != TextureImporterType.NormalMap)
            {
                textureImporter.textureType = TextureImporterType.NormalMap;
                textureImporter.SaveAndReimport();
            }
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var materials = renderer.sharedMaterials;
                    Debug.Log("Tanker original surfaces: " + string.Join(", ", materials.Select(item => item == null ? "missing" : item.name)));
                    for (int i = 0; i < materials.Length; i++)
                    {
                        var original = materials[i];
                        if (original != null && original.HasProperty("_MainTex") && original.mainTexture != null) continue;
                        string materialPath = $"Assets/Game/Characters/Tanker/Tanker Surface {i}.mat";
                        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                        if (material == null)
                        {
                            material = new Material(Shader.Find("Standard"));
                            AssetDatabase.CreateAsset(material, materialPath);
                        }
                        material.mainTexture = albedo;
                        material.color = albedo != null ? Color.white : new Color(.40f, .44f, .31f);
                        material.SetFloat("_Glossiness", .18f);
                        if (normal != null) { material.SetTexture("_BumpMap", normal); material.EnableKeyword("_NORMALMAP"); }
                        materials[i] = material;
                        EditorUtility.SetDirty(material);
                    }
                    renderer.sharedMaterials = materials;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static RunnerBrain BuildTanker()
        {
            const string prefabPath = "Assets/Game/Prefabs/Enemies/Tanker.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<RunnerBrain>(prefabPath);
            if (prefab != null) return prefab;
            const string modelPath = "Assets/Game/Characters/Tanker/Tanker_Model.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
            var sourceController = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Game/Animations/Runner/Generated/Runner.controller");
            const string overridePath = "Assets/Game/Animations/Tanker/Tanker.overrideController";
            var overrides = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overridePath);
            if (overrides == null)
            {
                overrides = new AnimatorOverrideController(sourceController);
                AssetDatabase.CreateAsset(overrides, overridePath);
            }
            string[] originalNames = { "Zombie Idle", "Zombie Walk", "Zombie Run", "Zombie Reaction Hit", "Zombie Attack 1", "Zombie Attack 2", "Zombie Death" };
            string[] tankerNames = { "Zombie Idle", "Zombie Walk", "Zombie Walk", "Zombie Reaction Hit", "Zombie Punching 1", "Zombie Punching 2", "Zombie Death" };
            for (int i = 0; i < originalNames.Length; i++)
            {
                string name = tankerNames[i];
                string path = "Assets/Game/Animations/Tanker/Pumpkinhulk L Shaw@" + name + ".fbx";
                var clipImporter = (ModelImporter)AssetImporter.GetAtPath(path);
                clipImporter.animationType = ModelImporterAnimationType.Human;
                clipImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                var take = clipImporter.defaultClipAnimations.First();
                take.name = "Tanker " + name;
                take.loopTime = name.EndsWith("Idle") || name.EndsWith("Walk");
                take.loopPose = take.loopTime;
                take.lockRootHeightY = take.lockRootRotation = take.lockRootPositionXZ = true;
                clipImporter.clipAnimations = new[] { take };
                clipImporter.SaveAndReimport();
                overrides[originalNames[i]] = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(clip => clip.name == take.name);
            }
            EditorUtility.SetDirty(overrides);
            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Enemies/Runner.prefab"));
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            root.name = "Tanker";
            root.transform.position = Vector3.zero;
            UnityEngine.Object.DestroyImmediate(root.GetComponentInChildren<Animator>().gameObject);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath), root.transform);
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            model.transform.localScale = Vector3.one * (2.32f / BoundsOf(model).size.y);
            var bounds = BoundsOf(model);
            model.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var part in model.GetComponentsInChildren<Transform>()) part.gameObject.layer = root.layer;
            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = overrides;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var driver = root.GetComponent<RunnerAnimationDriver>();
            VillageSurvivorSetup.Set(driver, "animator", animator);
            var playback = new SerializedObject(driver);
            playback.FindProperty("attackClipLength1").floatValue = overrides["Zombie Attack 1"].length;
            playback.FindProperty("attackClipLength2").floatValue = overrides["Zombie Attack 2"].length;
            playback.ApplyModifiedPropertiesWithoutUndo();
            var brain = root.GetComponent<RunnerBrain>();
            var config = new SerializedObject(brain);
            config.FindProperty("enemyType").stringValue = "Tanker";
            config.ApplyModifiedPropertiesWithoutUndo();
            var capsule = root.GetComponent<CapsuleCollider>();
            capsule.height = 2.32f; capsule.radius = .49f; capsule.center = Vector3.up * 1.16f;
            var agent = root.GetComponent<NavMeshAgent>();
            agent.height = 2.32f; agent.radius = .49f;
            var result = PrefabUtility.SaveAsPrefabAsset(root, prefabPath).GetComponent<RunnerBrain>();
            UnityEngine.Object.DestroyImmediate(root);
            return result;
        }

        private static void RemoveMapThree()
        {
            ProjectBackups.PreserveAsset(GameScenes.Extraction, "BeforeRemovingMapThree");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenes.Extraction) != null)
                AssetDatabase.DeleteAsset(GameScenes.Extraction);
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private static Bounds BoundsOf(GameObject item)
        {
            var renderers = item.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }
    }
}
