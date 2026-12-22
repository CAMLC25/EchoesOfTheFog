using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Interaction;
using EchoesOfTheFog.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace EchoesOfTheFog.Editor
{
    public static class VillageCampaignSetup
    {
        public static void Apply()
        {
            foreach (string path in new[] { GameScenes.MainMenu, GameScenes.Forest, GameScenes.Village })
                ProjectBackups.PreserveAsset(path, "BeforeVillageCampaignSetup");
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
    }
}
