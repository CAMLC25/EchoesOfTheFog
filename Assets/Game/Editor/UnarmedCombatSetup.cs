using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EchoesOfTheFog.Editor
{
    public static class UnarmedCombatSetup
    {
        private const string AnimationRoot = "Assets/Game/Animations/Player/";
        private const string ControllerPath = AnimationRoot + "Generated/ElenaRifle.controller";

        public static void Apply()
        {
            ProjectBackups.PreserveAsset(ControllerPath, "BeforeUnarmedCombat");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            ConfigureAction(controller, "Hit To Body", "BodyHit", 680);
            ConfigureAction(controller, "Hook Punch", "HookPunch", 440);
            ConfigurePunchTiming(controller);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        public static void ApplyPunchTiming()
        {
            ProjectBackups.PreserveAsset(ControllerPath, "BeforeFasterHookPunch");
            ConfigurePunchTiming(AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath));
            AssetDatabase.SaveAssets();
        }

        private static void ConfigurePunchTiming(AnimatorController controller)
        {
            var machine = controller.layers[0].stateMachine;
            var punch = machine.states.Select(item => item.state).Single(state => state.name == "Hook Punch");
            var enter = machine.anyStateTransitions.Single(transition => transition.destinationState == punch);
            punch.speed = 2.5f;
            enter.offset = .12f;
            enter.duration = .035f;
            EditorUtility.SetDirty(punch);
            EditorUtility.SetDirty(enter);
        }

        private static void ConfigureAction(AnimatorController controller, string name, string trigger, float x)
        {
            string path = AnimationRoot + name + ".fbx";
            ProjectBackups.PreserveAsset(path, "BeforeUnarmedCombat");
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            var take = importer.defaultClipAnimations.OrderByDescending(item => item.lastFrame - item.firstFrame).First();
            take.name = name;
            take.loopTime = take.loopPose = false;
            take.lockRootPositionXZ = take.lockRootHeightY = take.lockRootRotation = true;
            take.heightFromFeet = true;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.clipAnimations = new[] { take };
            importer.SaveAndReimport();
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(item => item.name == name);
            if (!clip.humanMotion) throw new InvalidOperationException(name + " did not import as Humanoid.");

            var machine = controller.layers[0].stateMachine;
            var state = machine.states.Select(item => item.state).FirstOrDefault(item => item.name == name);
            if (state == null)
            {
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
                state = machine.AddState(name, new Vector3(x, 360, 0));
                var enter = machine.AddAnyStateTransition(state);
                enter.canTransitionToSelf = false;
                enter.hasExitTime = false;
                enter.hasFixedDuration = true;
                enter.duration = .06f;
                enter.AddCondition(AnimatorConditionMode.If, 0, trigger);
                enter.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
                enter.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
                enter.AddCondition(AnimatorConditionMode.IfNot, 0, "Repairing");
                enter.AddCondition(AnimatorConditionMode.Less, .5f, "Armed");

                var exit = state.AddTransition(machine.defaultState);
                exit.hasExitTime = true;
                exit.exitTime = .95f;
                exit.hasFixedDuration = true;
                exit.duration = .10f;
                var draw = state.AddTransition(machine.defaultState);
                draw.hasExitTime = false;
                draw.hasFixedDuration = true;
                draw.duration = .08f;
                draw.AddCondition(AnimatorConditionMode.Greater, .5f, "Armed");
            }
            state.motion = clip;
            EditorUtility.SetDirty(state);
        }
    }
}
