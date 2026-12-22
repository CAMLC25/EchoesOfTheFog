using System;
using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Interaction;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace EchoesOfTheFog.Editor
{
    public static class PickupPlacementSetup
    {
        private const string ControllerPath = "Assets/Game/Animations/Player/Generated/ElenaRifle.controller";
        private const string RepairPath = "Assets/Game/Animations/Player/Repair.fbx";

        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConfigureRepair();
            foreach (string path in new[] { GameScenes.Forest, GameScenes.Village })
            {
                ProjectBackups.PreserveAsset(path, "BeforeGateAndClinicSupplies");
                var scene = EditorSceneManager.OpenScene(path);
                if (path == GameScenes.Forest) DressForest();
                else DressVillage();
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        public static void ConfigureRepair()
        {
            ProjectBackups.PreserveAsset(ControllerPath, "BeforePickupPlacement");
            ProjectBackups.PreserveAsset(RepairPath, "BeforeRepairAnimation");
            var importer = (ModelImporter)AssetImporter.GetAtPath(RepairPath);
            var take = importer.defaultClipAnimations.OrderByDescending(clip => clip.lastFrame - clip.firstFrame).First();
            take.name = "Repair";
            take.loopTime = take.loopPose = false;
            take.lockRootPositionXZ = take.lockRootHeightY = take.lockRootRotation = true;
            take.heightFromFeet = true;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.clipAnimations = new[] { take };
            importer.SaveAndReimport();

            var clip = AssetDatabase.LoadAllAssetsAtPath(RepairPath).OfType<AnimationClip>().Single(item => item.name == take.name);
            if (!clip.humanMotion) throw new InvalidOperationException("Repair.fbx needs a Humanoid animation.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var machine = controller.layers[0].stateMachine;
            var repair = machine.states.Select(item => item.state).FirstOrDefault(state => state.name == "Fixing");
            if (repair == null)
            {
                controller.AddParameter("Repairing", AnimatorControllerParameterType.Bool);
                repair = machine.AddState("Fixing", new Vector3(440, 165, 0));
                var start = machine.defaultState.AddTransition(repair);
                var stop = repair.AddTransition(machine.defaultState);
                start.hasExitTime = stop.hasExitTime = false;
                start.duration = stop.duration = .12f;
                start.AddCondition(AnimatorConditionMode.If, 0, "Repairing");
                stop.AddCondition(AnimatorConditionMode.IfNot, 0, "Repairing");
            }
            repair.motion = clip;
            SetRepairPlayback(repair);
        }

        public static void ApplyTransformerAndRepairSpeed()
        {
            ProjectBackups.PreserveAsset(ControllerPath, "BeforeTransformerUpgrade");
            ProjectBackups.PreserveAsset(GameScenes.Village, "BeforeTransformerUpgrade");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var repair = controller.layers[0].stateMachine.states.Select(item => item.state).Single(state => state.name == "Fixing");
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            var group = GameObject.Find("Generator station - temporary custom prop").transform;
            group.GetComponentInChildren<VillagePowerSwitch>().GetComponent<Renderer>().enabled = false;
            if (group.Find("Transformer cabinet") == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/ThirdParty/transformer_box/prefab/transformer_box.prefab");
                var prefabRenderer = source.GetComponent<MeshRenderer>();
                if (!prefabRenderer.sharedMaterial.shader.isSupported || ShaderUtil.ShaderHasError(prefabRenderer.sharedMaterial.shader))
                    throw new InvalidOperationException("Transformer cabinet material cannot be rendered.");
                var old = group.Find("Generator weathered casing");
                var target = old.GetComponent<Renderer>().bounds;
                var cabinet = (GameObject)PrefabUtility.InstantiatePrefab(source, group);
                cabinet.name = "Transformer cabinet";
                var renderer = cabinet.GetComponent<MeshRenderer>();
                var size = renderer.bounds.size;
                cabinet.transform.localScale = new Vector3(target.size.x / size.x, target.size.y / size.y, target.size.z / size.z);
                cabinet.transform.position += target.center - renderer.bounds.center;
                var collider = cabinet.GetComponent<BoxCollider>();
                var meshBounds = cabinet.GetComponent<MeshFilter>().sharedMesh.bounds;
                collider.center = meshBounds.center;
                collider.size = meshBounds.size;
                old.gameObject.SetActive(false);
                foreach (Transform child in group)
                    if (child.name == "Cooling grille") child.gameObject.SetActive(false);
            }
            EditorSceneManager.SaveScene(scene);
            SetRepairPlayback(repair);
        }

        public static void ApplyVillagePowerLights()
        {
            ProjectBackups.PreserveAsset(GameScenes.Village, "BeforeVillagePowerLights");
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            var route = UnityEngine.Object.FindFirstObjectByType<EchoesOfTheFog.Mission.VillageRoute>();
            route.restoredLights = GameObject.Find("Blackwood Village Environment")
                .GetComponentsInChildren<Light>(true)
                .Where(light => light.type == LightType.Point || light.type == LightType.Spot).ToArray();
            foreach (var light in route.restoredLights)
                light.enabled = false;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void SetRepairPlayback(AnimatorState repair)
        {
            repair.speed = 1.5f;
            EditorUtility.SetDirty(repair);
            AssetDatabase.SaveAssets();
            Debug.Log($"Fixing playback duration: {repair.motion.averageDuration / repair.speed:F2} seconds");
        }

        private static void DressForest()
        {
            var group = GameObject.Find("Field supply caches").transform;
            var gate = GameObject.Find("VillageEntrance").transform.position;
            var location = gate + new Vector3(3.2f, 0, -2.5f);
            var supplies = Supplies();
            AddSupplyTable(group, "Gate supply table", location, 9f, supplies);
            RemoveOldSupports(group, "Abandoned equipment case", "Gate supply table");
            GameObject.Find("Forest supplies").SetActive(false);
        }

        private static void DressVillage()
        {
            var group = GameObject.Find("Field supply caches").transform;
            AddSupplyTable(group, "Clinic interior supply table", new Vector3(2.75f, 0, 100.95f), 1.6f, Supplies());
            RemoveOldSupports(group, "Clinic interior supply table");
            foreach (var table in GameObject.Find("Blackwood Village Environment").transform.Cast<Transform>()
                .Where(item => item.name == "Prop_LargeTable_A")) table.gameObject.SetActive(false);
            VillageMovementPolish.RebakeNavigation();
        }

        private static SupplyPickup[] Supplies() => UnityEngine.Object.FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None)
            .OrderBy(item => item.Kind).ThenBy(item => item.transform.position.x).ToArray();

        private static void RemoveOldSupports(Transform group, params string[] keep)
        {
            foreach (var item in group.Cast<Transform>().ToArray())
                if (!keep.Contains(item.name) && item.GetComponent<SupplyPickup>() == null)
                    item.gameObject.SetActive(false);
        }

        private static void AddSupplyTable(Transform group, string name, Vector3 location, float probeHeight, SupplyPickup[] items)
        {
            if (group.Find(name) != null) return;
            Physics.SyncTransforms();
            int mask = ~LayerMask.GetMask("Player", "Enemy", "Interactable");
            if (!Physics.Raycast(new Vector3(location.x, probeHeight, location.z), Vector3.down, out var ground, 12, mask, QueryTriggerInteraction.Ignore))
                throw new InvalidOperationException("Missing ground for " + name);
            if (probeHeight < 2 && ground.point.y < .35f)
                throw new InvalidOperationException("Missing clinic interior floor for " + name);

            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_LargeTable_A.prefab");
            var table = (GameObject)PrefabUtility.InstantiatePrefab(source, group);
            table.name = name;
            table.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            table.transform.localScale = Vector3.one * (.68f / BoundsOf(table).size.y);
            var bounds = BoundsOf(table);
            table.transform.position = ground.point - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            bounds = BoundsOf(table);
            var obstacle = table.AddComponent<NavMeshObstacle>();
            obstacle.center = table.transform.InverseTransformPoint(bounds.center);
            obstacle.size = bounds.size / table.transform.localScale.x;
            obstacle.carving = true;
            for (int i = 0; i < items.Length; i++)
            {
                int column = i % (items.Length / 2);
                float x = (column - (items.Length / 2 - 1) * .5f) * Mathf.Min(.36f, bounds.size.x / 3.5f);
                float z = items[i].Kind == SupplyKind.Ammo ? .17f : -.17f;
                PlacePickup(items[i], group, new Vector3(location.x + x, bounds.max.y + .018f, location.z + z));
            }
        }

        private static Bounds BoundsOf(GameObject item)
        {
            var renderers = item.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static void PlacePickup(SupplyPickup pickup, Transform group, Vector3 location)
        {
            pickup.transform.SetParent(group, true);
            pickup.transform.position = location;
            PrefabUtility.RecordPrefabInstancePropertyModifications(pickup.transform);
        }

    }
}
