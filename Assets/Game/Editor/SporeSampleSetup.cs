using System;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Interaction;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.Enemy;
using EchoesOfTheFog.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EchoesOfTheFog.Editor
{
    public static class SporeSampleSetup
    {
        private const string Model = "Assets/Game/ThirdParty/Viruses_FREE/Prefabs/Virus 1 (4).prefab";
        private const string SampleName = "Spore sample";

        public static void ApplyRoutePresentation()
        {
            ApplySampleHud(GameScenes.Forest);
        }

        public static void ApplyVillageSampleHud() => ApplySampleHud(GameScenes.Village);

        private static void ApplySampleHud(string path)
        {
            var scene = EditorSceneManager.OpenScene(path);
            ProjectBackups.PreserveAsset(path, "BeforeSporeRoutePresentation");
            var hud = UnityEngine.Object.FindFirstObjectByType<PlayerSuppliesHUD>();
            var panel = (RectTransform)hud.inventoryPanel.transform;
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, 152);
            var status = panel.Find("Spore status")?.GetComponent<TMP_Text>();
            if (status == null)
                status = ForestGameFlowSetup.Label(panel, "Spore status", "Mẫu bào tử · Chưa thu", 20, 102, 326, 30, 22);
            status.alignment = TextAlignmentOptions.MidlineLeft;
            status.color = new Color(.76f, .90f, .89f);
            var label = new SerializedObject(hud);
            label.FindProperty("sporeStatusLabel").objectReferenceValue = status;
            label.ApplyModifiedPropertiesWithoutUndo();
            OddfolkConfirmationPreview.StyleHudTypography(panel);
            EditorSceneManager.SaveScene(scene);
        }

        public static void Apply()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            var material = source == null ? null : source.GetComponentInChildren<Renderer>()?.sharedMaterial;
            if (material == null || material.shader == null || material.shader.name == "Hidden/InternalErrorShader" ||
                !material.shader.isSupported || ShaderUtil.ShaderHasError(material.shader))
                throw new InvalidOperationException("The spore sample's shader failed to import: " + Model);

            var scene = EditorSceneManager.OpenScene(GameScenes.Forest);
            var mission = UnityEngine.Object.FindFirstObjectByType<ForestMission>();
            ProjectBackups.PreserveAsset(GameScenes.Forest, "BeforeForestSporeHunt");
            if (mission.GetComponent<ForestSporeHunt>() == null)
            {
                foreach (var enemy in UnityEngine.Object.FindObjectsByType<RunnerBrain>(FindObjectsSortMode.None))
                    enemy.gameObject.SetActive(false);
                var hunt = mission.gameObject.AddComponent<ForestSporeHunt>();
                var template = CreateSample(source, hunt);
                var data = new SerializedObject(hunt);
                data.FindProperty("mission").objectReferenceValue = mission;
                data.FindProperty("runnerPrefab").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Enemies/Runner.prefab").GetComponent<RunnerBrain>();
                data.FindProperty("sampleTemplate").objectReferenceValue = template;
                data.ApplyModifiedPropertiesWithoutUndo();
                var missionData = new SerializedObject(mission);
                missionData.FindProperty("sporeHunt").objectReferenceValue = hunt;
                missionData.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.SaveScene(scene);
            }

            scene = EditorSceneManager.OpenScene(GameScenes.Village);
            var legacySample = GameObject.Find("Clinic interior supply table")?.transform.Find(SampleName);
            if (legacySample != null)
            {
                ProjectBackups.PreserveAsset(GameScenes.Village, "BeforeForestSporeHunt");
                UnityEngine.Object.DestroyImmediate(legacySample.gameObject);
                EditorSceneManager.SaveScene(scene);
            }

            scene = EditorSceneManager.OpenScene(GameScenes.MainMenu);
            ProjectBackups.PreserveAsset(GameScenes.MainMenu, "BeforeForestSporeHunt");
            var story = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Story/Story panel");
            story.Find("First objective/First objective description").GetComponent<TMP_Text>().text = ForestMission.SporeObjective;
            var body = story.Find("Story body").GetComponent<TMP_Text>();
            int lastParagraph = body.text.LastIndexOf("\n\n", StringComparison.Ordinal);
            if (lastParagraph >= 0)
                body.text = body.text.Substring(0, lastParagraph + 2) +
                    "Trước mắt là bìa rừng. Hạ 10 Runner và thu mẫu bào tử rơi từ một trong số chúng. Sau đó, lần theo ánh đèn, qua cầu gỗ và vào làng Blackwood.";
            EditorSceneManager.SaveScene(scene);
        }

        private static SporeSamplePickup CreateSample(GameObject source, ForestSporeHunt hunt)
        {
            var root = new GameObject(SampleName) { layer = LayerMask.NameToLayer("Interactable") };
            root.transform.SetParent(hunt.transform, false);

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
            foreach (var collider in visual.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 30, 0));
            var renderer = visual.GetComponentInChildren<Renderer>();
            var size = renderer.bounds.size;
            visual.transform.localScale *= .26f / Mathf.Max(size.x, size.y, size.z);
            var bounds = renderer.bounds;
            visual.transform.position += root.transform.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0, .15f, 0);
            trigger.size = new Vector3(.34f, .34f, .34f);
            var pickup = new SerializedObject(root.AddComponent<SporeSamplePickup>());
            pickup.FindProperty("hunt").objectReferenceValue = hunt;
            pickup.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);
            return root.GetComponent<SporeSamplePickup>();
        }
    }
}
