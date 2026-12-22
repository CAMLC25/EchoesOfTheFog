using System;
using System.IO;
using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Mission;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace EchoesOfTheFog.Editor
{
    public static class VillageSurvivorSetup
    {
        private const string Animations = "Assets/Game/Animations/NPC";
        private const string Prefabs = "Assets/Game/Prefabs/NPC";
        private static readonly string[] Models =
        {
            "Assets/Game/Characters/NPC/Sister/Sister_Model.fbx",
            "Assets/Game/Characters/NPC/Villager/Villager_Model_01.fbx",
            "Assets/Game/Characters/NPC/Villager/Villager_Model_02.fbx"
        };
        private static readonly string[] Clips =
            { "Sitting Idle", "Standing UP", "Idle", "Walking", "Running", "HitReaction", "Death" };

        [MenuItem("Tools/Echoes of the Fog/Set Up Village Survivors")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            var route = UnityEngine.Object.FindFirstObjectByType<VillageRoute>();
            if (UnityEngine.Object.FindAnyObjectByType<VillageSurvivor>() != null)
                throw new InvalidOperationException("Village survivors already configured.");
            ProjectBackups.PreserveAsset(GameScenes.Village, "BeforeVillageSurvivors");
            Directory.CreateDirectory(Prefabs);
            foreach (string path in Models)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = false;
                importer.SaveAndReimport();
                var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().Single();
                if (!avatar.isValid || !avatar.isHuman) throw new InvalidOperationException("Invalid Humanoid Avatar: " + path);
            }

            var clips = Clips.Select(ImportClip).ToArray();
            var controller = CreateController(clips);
            Set(route, "sister", Spawn(Models[0], "Sister", controller, new Vector3(-1.65f, 0, 92)));
            Set(route, "villager", Spawn(Models[1], "Villager", controller, new Vector3(1.65f, 0, 92)));
            Set(route, "dialogueLabel", CreateDialogue(route));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static AnimationClip ImportClip(string name)
        {
            string path = Animations + "/NPC@" + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            var clip = importer.defaultClipAnimations.Single();
            clip.loopTime = name == "Sitting Idle" || name == "Idle" || name == "Walking" || name == "Running";
            clip.loopPose = name == "Walking" || name == "Running";
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            clip.keepOriginalPositionY = true;
            importer.clipAnimations = new[] { clip };
            importer.SaveAndReimport();
            var imported = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Single(item => !item.name.StartsWith("__preview__"));
            if (!imported.humanMotion || imported.length <= 0) throw new InvalidOperationException("Invalid Humanoid clip: " + path);
            Debug.Log($"Survivor clip {name}: {imported.length:F2}s, loop={imported.isLooping}, speed={imported.averageSpeed}");
            return imported;
        }

        private static AnimatorController CreateController(AnimationClip[] clip)
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(Animations + "/VillageSurvivor.controller");
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var machine = controller.layers[0].stateMachine;
            var follow = machine.AddState("Follow");
            machine.defaultState = follow;
            var locomotion = new BlendTree { name = "Survivor locomotion", blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(locomotion, controller);
            locomotion.AddChild(clip[2], 0);
            locomotion.AddChild(clip[3], 2);
            locomotion.AddChild(clip[4], 4.5f);
            follow.motion = locomotion;
            var hit = machine.AddState("Hit");
            hit.motion = clip[5];
            var recover = hit.AddTransition(follow);
            recover.hasExitTime = true;
            recover.exitTime = .9f;
            recover.duration = .12f;
            machine.AddState("Death").motion = clip[6];
            return controller;
        }

        internal static VillageSurvivor Spawn(string modelPath, string name, AnimatorController controller, Vector3 point)
        {
            if (!NavMesh.SamplePosition(point, out var floor, 1.25f, NavMesh.AllAreas))
                throw new InvalidOperationException("No NavMesh by the clinic for " + name);
            var root = new GameObject(name);
            try
            {
                root.layer = LayerMask.NameToLayer("Interactable");
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath), root.transform);
                visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                visual.transform.localScale = Vector3.one;
                var renderers = visual.GetComponentsInChildren<SkinnedMeshRenderer>();
                var bounds = renderers.First().bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                if (bounds.size.y < .001f) throw new InvalidOperationException("Invalid survivor mesh bounds.");
                float scale = 1.72f / bounds.size.y;
                visual.transform.localScale *= scale;
                visual.transform.localPosition = Vector3.down * bounds.min.y * scale;
                var animator = visual.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                var survivor = root.AddComponent<VillageSurvivor>();
                var agent = root.GetComponent<NavMeshAgent>();
                agent.radius = .28f; agent.height = 1.72f; agent.stoppingDistance = .4f;
                agent.acceleration = 10; agent.angularSpeed = 500;
                agent.enabled = false;
                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.isTrigger = true; capsule.radius = .34f; capsule.height = 1.6f; capsule.center = Vector3.up * .8f;
                Set(survivor, "animator", animator);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/" + name + ".prefab");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.SetPositionAndRotation(floor.position, Quaternion.Euler(0, 180, 0));
                return instance.GetComponent<VillageSurvivor>();
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static TMP_Text CreateDialogue(VillageRoute route)
        {
            var canvas = route.objectiveLabel.canvas;
            var panel = new GameObject("Survivor dialogue", typeof(RectTransform), typeof(Image));
            var rect = panel.GetComponent<RectTransform>();
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
            rect.anchoredPosition = new Vector2(0, 174);
            rect.sizeDelta = new Vector2(930, 62);
            var image = panel.GetComponent<Image>(); image.color = new Color(.035f, .06f, .06f, .93f); image.raycastTarget = false;
            var label = new GameObject("Line", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(rect, false);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(14, 0); label.rectTransform.offsetMax = new Vector2(-14, 0);
            label.font = MainMenuTypography.GetFontAsset(); label.fontSize = 26; label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            panel.SetActive(false);
            return label;
        }

        internal static void Set(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
