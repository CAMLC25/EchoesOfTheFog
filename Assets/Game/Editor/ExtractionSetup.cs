using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Enemy;
using EchoesOfTheFog.Interaction;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.Player;
using EchoesOfTheFog.UI;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EchoesOfTheFog.Editor
{
    public static class ExtractionSetup
    {
        private const string Art = "Assets/Game/Art/Extraction";

        public static void Apply()
        {
            foreach (string path in new[] { GameScenes.MainMenu, GameScenes.Forest, GameScenes.Village, GameScenes.Extraction })
                ProjectBackups.PreserveAsset(path, "BeforeExtraction");
            UpdateSupplies(GameScenes.Forest, 1);
            UpdateSupplies(GameScenes.Village, 2);
            LinkMenu();
            VillageFinaleSetup.Apply();
            EditorBuildSettings.scenes = new[] { GameScenes.MainMenu, GameScenes.Forest, GameScenes.Village }
                .Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
            AssetDatabase.SaveAssets();
        }

        private static void UpdateSupplies(string path, int count)
        {
            var scene = EditorSceneManager.OpenScene(path);
            var group = GameObject.Find("Field supply caches").transform;
            float center = group.Find(count == 1 ? "Gate supply table" : "Clinic interior supply table").position.x;
            foreach (var kind in new[] { SupplyKind.Ammo, SupplyKind.Medkit })
            {
                var supplies = group.GetComponentsInChildren<SupplyPickup>(true).Where(item => item.Kind == kind)
                    .OrderBy(item => item.transform.position.x).ToArray();
                for (int i = 0; i < supplies.Length; i++)
                {
                    var supply = supplies[i];
                    supply.gameObject.SetActive(i < count);
                    if (i >= count) continue;
                    var position = supply.transform.position;
                    position.x = center + (i - (count - 1) * .5f) * .4f;
                    position.x += kind == SupplyKind.Ammo ? -.23f : .23f;
                    supply.transform.position = position;
                }
            }
            EditorSceneManager.SaveScene(scene);
        }

        private static void LinkMenu()
        {
            var scene = EditorSceneManager.OpenScene(GameScenes.MainMenu);
            var controller = Object.FindFirstObjectByType<MainMenuController>();
            var start = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(item => item.name == "StartButton");
            var guide = start.transform.parent.Find("GuideButton").GetComponent<RectTransform>();
            var existing = guide.parent.Find("CheckpointButton");
            var checkpoint = existing == null ? Object.Instantiate(guide.gameObject, guide.parent).GetComponent<Button>() : existing.GetComponent<Button>();
            if (existing == null)
            {
                checkpoint.name = "CheckpointButton";
                checkpoint.onClick = new Button.ButtonClickedEvent();
                checkpoint.GetComponentInChildren<TMPro.TMP_Text>().text = "TIẾP TỤC";
                UnityEventTools.AddPersistentListener(checkpoint.onClick, controller.ResumeCheckpoint);
            }
            checkpoint.GetComponent<RectTransform>().anchoredPosition = guide.anchoredPosition + Vector2.right * 398f;
            VillageSurvivorSetup.Set(controller, "checkpointButton", checkpoint);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BuildExtraction()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!AssetDatabase.IsValidFolder(Art)) AssetDatabase.CreateFolder("Assets/Game/Art", "Extraction");
            var yard = new GameObject("Blackwood extraction yard").transform;
            var ground = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/ForestEntryStudy/Materials/ForestFloor.mat");
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Village/Village bank stone.mat");
            var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Village/Weathered bridge wood.mat");
            var steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Village/Generator painted steel.mat");
            Box(yard, "Compacted earth", new Vector3(0, -.25f, 17), new Vector3(100, .5f, 98), ground);
            var mist = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/ForestEntryStudy/Materials/OvercastCubemap.mat");
            RenderSettings.skybox = mist;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.35f, .43f, .46f);
            RenderSettings.fogStartDistance = 16;
            RenderSettings.fogEndDistance = 88;
            RenderSettings.ambientLight = new Color(.42f, .49f, .52f);
            var sun = new GameObject("Overcast light").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = .82f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(39, -32, 0);
            Box(yard, "Yard traffic lane", new Vector3(0, -.035f, 13), new Vector3(7.8f, .08f, 70), stone);
            var random = new System.Random(31045);
            for (int i = 0; i < 116; i++)
            {
                float x = (float)random.NextDouble() * 34 + 16;
                float z = (float)random.NextDouble() * 90 - 23;
                var tree = Place(yard, "Assets/Game/Prefabs/Environment/Tree/TreeCreator_Small_B.prefab",
                    new Vector3(i % 2 == 0 ? -x : x, -.08f, z), random.Next(360), .8f + (float)random.NextDouble() * .9f);
                foreach (var collider in tree.GetComponentsInChildren<Collider>()) collider.enabled = false;
            }
            foreach (int side in new[] { -1, 1 })
            {
                Box(yard, "Exit wall", new Vector3(side * 10.6f, .55f, 36), new Vector3(14.2f, 1.1f, .56f), stone);
                Box(yard, "Gate pillar", new Vector3(side * 3.75f, 1.5f, 36), new Vector3(.68f, 3, .7f), stone);
                for (int i = 0; i < 7; i++)
                    Place(yard, "Assets/Game/ThirdParty/Flooded_Grounds/Prefabs/Buildings/Structures1/Struct_Fence2_Mid_A.prefab", new Vector3(side * 17.2f, 0, -5 + i * 6), 90, 1f);
                foreach (float z in new[] { 2f, 18f, 31f })
                {
                    Box(yard, "Concrete cover", new Vector3(side * (z == 18 ? 8 : 10), .5f, z), new Vector3(4.4f, 1, .68f), stone);
                    Lamp(yard, new Vector3(side * 5.6f, 3.4f, z), wood);
                }
            }
            Place(yard, "Assets/Game/ThirdParty/Flooded_Grounds/Prefabs/Buildings/GuardHouse/GuardHouse_A.prefab", new Vector3(-11, 0, 24), 90, .48f);
            Place(yard, "Assets/Game/ThirdParty/Flooded_Grounds/Prefabs/Buildings/Structures1/Struct_Kiosk_A.prefab", new Vector3(12, 0, 9), -90, .55f);
            var gate = new GameObject("Sliding exit grille").transform;
            gate.SetParent(yard); gate.position = new Vector3(0, 0, 36);
            for (int i = -7; i <= 7; i++) Box(gate, "Gate bar", new Vector3(i * .46f, 1.48f, 0), new Vector3(.10f, 2.96f, .13f), steel, true);
            Box(gate, "Top rail", new Vector3(0, 2.94f, 0), new Vector3(7, .18f, .19f), steel, true);
            Box(gate, "Bottom rail", new Vector3(0, .28f, 0), new Vector3(7, .15f, .19f), steel, true);
            Box(yard, "Gate collision", new Vector3(0, 1.35f, 36), new Vector3(7.2f, 2.7f, .14f), steel).GetComponent<MeshRenderer>().enabled = false;
            Sign(yard, new Vector3(0, 3.7f, 35.5f), "LỐI RA BLACKWOOD", 0);

            var truck = new GameObject("Extraction vehicle").transform;
            truck.SetParent(yard);
            truck.position = new Vector3(0, 0, 22.6f);
            DressTruck(truck, steel);
            var player = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Player/PlayerCapsule.prefab"))).GetComponent<PlayerInputReader>();
            player.transform.position = new Vector3(0, .07f, -8);
            var main = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CinemachineBrain));
            main.tag = "MainCamera";
            main.transform.position = new Vector3(0, 2.8f, -11);
            main.GetComponent<Camera>().farClipPlane = 150;
            var cinema = new GameObject("Departure camera").AddComponent<Camera>();
            cinema.transform.position = new Vector3(10, 3.8f, 28);
            cinema.depth = 4; cinema.enabled = false;
            var interact = new GameObject("Truck ignition");
            interact.layer = LayerMask.NameToLayer("Interactable");
            interact.transform.position = new Vector3(1.85f, .88f, 21.45f);
            var trigger = interact.AddComponent<SphereCollider>(); trigger.radius = .54f; trigger.isTrigger = true;
            var mission = interact.AddComponent<ExtractionMission>();
            mission.player = player; mission.truck = truck; mission.gate = gate; mission.escapeCamera = cinema;
            mission.getaway = new GameObject("Getaway destination").transform; mission.getaway.position = new Vector3(0, 0, 62);
            mission.runnerPrefab = AssetDatabase.LoadAssetAtPath<RunnerBrain>("Assets/Game/Prefabs/Enemies/Runner.prefab");
            mission.spawnPoints = new[] { new Vector3(-15, 0, 9), new Vector3(15, 0, 14), new Vector3(8, 0, -8), new Vector3(-8, 0, 29) }
                .Select(point => { var item = new GameObject("Runner entry").transform; item.position = point; item.SetParent(yard); return item; }).ToArray();
            mission.survivors = AddParty(yard);
            SetUpUI(mission);
            foreach (var entry in new[] { ("Ammo", new Vector3(-5, .74f, 17)), ("Medkit", new Vector3(-4.55f, .74f, 17)) })
            {
                var pickup = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/Items/{entry.Item1}Pickup.prefab"), yard);
                pickup.transform.position = entry.Item2;
            }
            Box(yard, "Emergency supplies crate", new Vector3(-4.78f, .36f, 17), new Vector3(1.05f, .72f, .67f), steel);

            var surface = yard.gameObject.AddComponent<NavMeshSurface>(); surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~LayerMask.GetMask("Player", "Enemy", "Interactable");
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            AssetDatabase.CreateAsset(surface.navMeshData, Art + "/Extraction NavMesh.asset");
            EditorSceneManager.SaveScene(scene, GameScenes.Extraction);
        }

        private static GameObject AddParty(Transform parent)
        {
            var party = new GameObject("Three rescued survivors"); party.transform.SetParent(parent);
            string[] names = { "Sister", "Villager", "Villager 02" };
            string[] models = { "Sister_Model", "Villager_Model_01", "Villager_Model_02" };
            for (int i = 0; i < names.Length; i++)
            {
                var npc = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/NPC/{names[i]}.prefab"), party.transform);
                npc.transform.SetPositionAndRotation(new Vector3(-2.8f - i * .85f, 0, 21.9f - i * .75f), Quaternion.Euler(0, 125, 0));
                Object.DestroyImmediate(npc.GetComponent<VillageSurvivor>());
                foreach (var collider in npc.GetComponentsInChildren<Collider>()) collider.enabled = false;
                var animator = npc.GetComponentInChildren<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"Assets/Game/Animations/NPC/{models[i]}.overrideController");
            }
            return party;
        }

        private static void RefineExtraction()
        {
            var scene = EditorSceneManager.OpenScene(GameScenes.Extraction);
            var mission = Object.FindFirstObjectByType<ExtractionMission>();
            var existing = mission.truck.Find("Prop_Car_A");
            if (existing != null)
            {
                if (Quaternion.Angle(existing.rotation, Quaternion.Euler(0, -90, 0)) < .1f) return;
                existing.RotateAround(mission.truck.position, Vector3.up, 180f);
                EditorSceneManager.SaveScene(scene);
                return;
            }
            foreach (Transform part in mission.gate)
            {
                var local = part.localPosition;
                part.localPosition = new Vector3(local.x, local.y, 0);
            }
            foreach (Transform part in mission.truck.Cast<Transform>().ToArray()) Object.DestroyImmediate(part.gameObject);
            var steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Village/Generator painted steel.mat");
            DressTruck(mission.truck, steel);
            var surface = Object.FindFirstObjectByType<NavMeshSurface>();
            var original = surface.navMeshData;
            Physics.SyncTransforms();
            surface.RemoveData(); surface.BuildNavMesh();
            var baked = surface.navMeshData;
            surface.RemoveData(); EditorUtility.CopySerialized(baked, original);
            surface.navMeshData = original; surface.AddData();
            Object.DestroyImmediate(baked); EditorUtility.SetDirty(original);
            EditorSceneManager.SaveScene(scene);
        }

        private static void DressTruck(Transform truck, Material steel)
        {
            var model = Place(truck, "Assets/Game/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_Car_A.prefab", truck.position, -90, 1.17f);
            var proxy = Box(truck, "Vehicle collision", new Vector3(0, .7f, 0), new Vector3(2.4f, 1.4f, 5.4f), steel, true);
            proxy.GetComponent<MeshRenderer>().enabled = false;
            foreach (var collider in model.GetComponentsInChildren<Collider>()) collider.enabled = false;
        }

        private static void SetUpUI(ExtractionMission mission)
        {
            var canvas = new GameObject("Extraction objective canvas", typeof(Canvas), typeof(CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            var objective = Card(canvas.transform, "Extraction objective", Vector2.one, new Vector2(-22, -22), new Vector2(500, 112));
            mission.objectiveLabel = ForestGameFlowSetup.Label(objective, "Objective", "", 12, 8, 476, 48, 30);
            mission.detailLabel = ForestGameFlowSetup.Label(objective, "Detail", "", 12, 60, 476, 36, 23);
            var prompt = Card(canvas.transform, "Truck prompt", new Vector2(.5f, 0), new Vector2(0, 105), new Vector2(540, 56));
            mission.promptLabel = ForestGameFlowSetup.Label(prompt, "Prompt", "", 8, 0, 524, 56, 26);
            SuppliesSetup.CreateUI(mission.player.GetComponent<PlayerSupplies>());
            ForestGameFlowSetup.CreateUI(mission.player);
            BlackwoodHudAndCanalSetup.StyleGameplay();
            mission.flow = Object.FindFirstObjectByType<ForestGameFlow>();
            mission.victoryPanel = ForestGameFlowSetup.Panel(mission.flow.transform, "Victory", "ĐÃ THOÁT BLACKWOOD", "");
            var card = mission.victoryPanel.transform.Find("Card");
            mission.resultLabel = card.Find("Description").GetComponent<TMPro.TMP_Text>();
            UnityEventTools.AddPersistentListener(ForestGameFlowSetup.Button(card, "VictoryMenuButton", "VỀ MENU", 310).onClick, mission.flow.ReturnToMenu);
            mission.victoryPanel.SetActive(false);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private static RectTransform Card(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var card = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            card.SetParent(parent, false); card.anchorMin = card.anchorMax = card.pivot = anchor; card.anchoredPosition = offset; card.sizeDelta = size;
            var image = card.GetComponent<Image>(); image.color = new Color(.03f, .07f, .075f, .92f);
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/UI/RoundedHud.png"); image.type = Image.Type.Sliced; image.raycastTarget = false;
            return card;
        }

        private static void Lamp(Transform parent, Vector3 point, Material wood)
        {
            Box(parent, "Work light pole", point - Vector3.up * 1.7f, new Vector3(.15f, 3.4f, .15f), wood);
            var light = new GameObject("Yard work light").AddComponent<Light>(); light.transform.SetParent(parent); light.transform.position = point;
            light.color = new Color(1, .74f, .49f); light.range = 9; light.intensity = 2.2f;
        }

        private static void Sign(Transform parent, Vector3 point, string content, float yaw)
        {
            var sign = new GameObject(content).AddComponent<TMPro.TextMeshPro>(); sign.transform.SetParent(parent);
            sign.transform.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0));
            sign.font = MainMenuTypography.GetFontAsset(); sign.text = content; sign.fontSize = 3.2f;
            sign.alignment = TMPro.TextAlignmentOptions.Center; sign.rectTransform.sizeDelta = new Vector2(9, 1.3f);
        }

        private static GameObject Place(Transform parent, string path, Vector3 position, float yaw, float scale)
        {
            var item = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            item.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0)); item.transform.localScale = Vector3.one * scale;
            var renderers = item.GetComponentsInChildren<MeshRenderer>(); var bounds = renderers[0].bounds;
            foreach (var render in renderers) bounds.Encapsulate(render.bounds);
            item.transform.position = position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            return item;
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool local = false)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.name = name; box.transform.SetParent(parent, false);
            if (local) box.transform.localPosition = position; else box.transform.position = position;
            box.transform.localScale = size; box.GetComponent<Renderer>().sharedMaterial = material; return box;
        }
    }
}
