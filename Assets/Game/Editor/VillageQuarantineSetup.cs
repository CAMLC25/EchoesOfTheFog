using System;
using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Enemy;
using EchoesOfTheFog.Mission;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace EchoesOfTheFog.Editor
{
    public static class VillageQuarantineSetup
    {
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            var route = UnityEngine.Object.FindFirstObjectByType<VillageRoute>();
            if (GameObject.Find("Quarantine checkpoint") != null)
                throw new InvalidOperationException("Quarantine checkpoint already exists.");
            ProjectBackups.PreserveAsset(GameScenes.Village, "BeforeVillageQuarantine");
            route.bridgePivot.name = "Fixed timber bridge";
            route.bridgePivot.localRotation = Quaternion.identity;
            route.bridgeFloor.enabled = true;
            route.bridgeBlocker.transform.position = new Vector3(0, 1.5f, 37);
            route.bridgeBlocker.size = new Vector3(5.2f, 4, 1.8f);
            route.bridgeBlocker.enabled = false;

            var checkpoint = new GameObject("Quarantine checkpoint").transform;
            checkpoint.SetParent(route.bridgePivot.parent);
            checkpoint.position = new Vector3(0, .15f, 37);
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Village/Generator painted steel.mat");
            for (int side = -1; side <= 1; side += 2)
            {
                Part(checkpoint, "Steel post", new Vector3(side * 2.22f, 1.65f, 0), new Vector3(.22f, 3.3f, .45f), material);
                var leaf = new GameObject(side < 0 ? "Left sliding gate" : "Right sliding gate").transform;
                leaf.SetParent(checkpoint, false);
                leaf.localPosition = Vector3.right * side * 1.05f;
                for (int i = 0; i < 7; i++)
                    Part(leaf, "Gate bar", new Vector3(-.96f + i * .32f, 1.6f, 0), new Vector3(.09f, 3.2f, .10f), material);
                for (int i = 0; i < 3; i++)
                    Part(leaf, "Gate crossbar", new Vector3(0, .3f + i * 1.3f, 0), new Vector3(2.1f, .13f, .14f), material);
                VillageSurvivorSetup.Set(route, side < 0 ? "gateLeft" : "gateRight", leaf);
            }
            Part(checkpoint, "Gate track", new Vector3(0, 3.3f, 0), new Vector3(8.7f, .15f, .22f), material);
            var sign = new GameObject("Quarantine sign").AddComponent<TextMeshPro>();
            sign.transform.SetParent(checkpoint, false);
            sign.transform.localPosition = new Vector3(0, 3.8f, -.28f);
            sign.font = MainMenuTypography.GetFontAsset();
            sign.text = "CỔNG CÁCH LY";
            sign.fontSize = 3;
            sign.alignment = TextAlignmentOptions.Center;
            sign.rectTransform.sizeDelta = new Vector2(4, 1);
            var blocker = checkpoint.gameObject.AddComponent<BoxCollider>();
            blocker.center = new Vector3(0, 1.57f, 0);
            blocker.size = new Vector3(4.45f, 3.3f, .4f);
            blocker.enabled = false;
            VillageSurvivorSetup.Set(route, "gateCollision", blocker);

            Physics.SyncTransforms();
            Vector3 entrance = AddClinicEntrance(route);
            int safeArea = SafeArea();
            var protectedBank = new GameObject("Clinic bank navigation area").AddComponent<NavMeshModifierVolume>();
            protectedBank.transform.position = new Vector3(0, 0, 77);
            protectedBank.size = new Vector3(110, 12, 81);
            protectedBank.area = safeArea;
            var surface = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();
            var nav = surface.navMeshData;
            ProjectBackups.PreserveAsset(AssetDatabase.GetAssetPath(nav), "BeforeVillageQuarantine");
            surface.RemoveData();
            surface.BuildNavMesh();
            var rebuilt = surface.navMeshData;
            EditorUtility.CopySerialized(rebuilt, nav);
            surface.RemoveData();
            surface.navMeshData = nav;
            surface.AddData();
            UnityEngine.Object.DestroyImmediate(rebuilt);
            EditorUtility.SetDirty(nav);
            ConnectClinicDoor(entrance, safeArea);

            SetupSurvivors(route);
            MoveRunners(safeArea);
            blocker.enabled = true;
            route.bridgeBlocker.enabled = true;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static void Part(Transform parent, string name, Vector3 point, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = point;
            part.transform.localScale = size;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<BoxCollider>());
        }

        private static Vector3 AddClinicEntrance(VillageRoute route)
        {
            var cabin = UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)
                .First(item => item.name == "Cabin1" && item.bounds.center.z > 95);
            float front = cabin.bounds.min.z;
            RaycastHit porch = default;
            bool found = false;
            for (float z = front; z < cabin.bounds.center.z && !found; z += .1f)
            {
                found = cabin.Raycast(new Ray(new Vector3(0, 1.3f, z), Vector3.down), out porch, 1.25f)
                    && porch.normal.y > .85f && porch.point.y > .4f;
            }
            if (!found) throw new InvalidOperationException("Could not locate clinic porch floor: " + cabin.bounds);
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "Clinic entrance ramp";
            ramp.transform.SetParent(route.clinicTarget.parent);
            const float length = 3f;
            ramp.transform.SetPositionAndRotation(
                new Vector3(0, porch.point.y * .5f - .075f, porch.point.z - length * .5f + .22f),
                Quaternion.Euler(-Mathf.Atan2(porch.point.y, length) * Mathf.Rad2Deg, 0, 0));
            ramp.transform.localScale = new Vector3(3.2f, .15f, length);
            ramp.GetComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Village/Weathered bridge wood.mat");
            Debug.Log("Clinic porch at " + porch.point + ", cabin " + cabin.bounds);
            return porch.point;
        }

        private static void ConnectClinicDoor(Vector3 porch, int safeArea)
        {
            // The doorway is narrower than the bake agent diameter. The survivor agents fit through it.
            var cabin = UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)
                .First(item => item.name == "Cabin1" && item.bounds.center.z > 95);
            for (float x = -3; x <= 3; x += .15f)
            {
                float outsideZ = porch.z - 1.5f;
                float insideZ = porch.z + 3;
                if (cabin.Raycast(new Ray(new Vector3(x, porch.y + .55f, outsideZ), Vector3.forward), out _, 4.5f) ||
                    cabin.Raycast(new Ray(new Vector3(x, porch.y + 1.55f, outsideZ), Vector3.forward), out _, 4.5f)) continue;
                if (!NavMesh.SamplePosition(new Vector3(x, porch.y * .5f, outsideZ), out var outside, 1.8f, NavMesh.AllAreas) ||
                    !NavMesh.SamplePosition(new Vector3(x, porch.y, insideZ), out var inside, 1.2f, NavMesh.AllAreas) ||
                    inside.position.z <= porch.z + 1) continue;
                var link = new GameObject("Clinic doorway navigation").AddComponent<NavMeshLink>();
                link.area = safeArea;
                link.startPoint = outside.position;
                link.endPoint = inside.position;
                link.bidirectional = true;
                link.UpdateLink();
                Debug.Log($"Clinic doorway link: {outside.position} to {inside.position}");
                return;
            }
            Debug.Log("No extra clinic doorway link was placed.");
        }

        private static int SafeArea()
        {
            const string name = "Clinic Safe Bank";
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]);
            var areas = settings.FindProperty("areas");
            for (int i = 3; i < areas.arraySize; i++)
            {
                var area = areas.GetArrayElementAtIndex(i).FindPropertyRelative("name");
                if (area.stringValue == name) return i;
                if (!string.IsNullOrEmpty(area.stringValue)) continue;
                area.stringValue = name;
                settings.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }
            throw new InvalidOperationException("No available NavMesh area.");
        }

        private static void SetupSurvivors(VillageRoute route)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Game/Animations/NPC/VillageSurvivor.controller");
            var states = controller.layers[0].stateMachine;
            states.defaultState = states.states.Single(state => state.state.name == "Follow").state;
            foreach (var state in states.states.Where(state => state.state.name == "Hide" || state.state.name == "Stand"))
                states.RemoveState(state.state);
            EditorUtility.SetDirty(states);
            var current = UnityEngine.Object.FindObjectsByType<VillageSurvivor>(FindObjectsSortMode.None);
            var sister = current.Single(item => item.name == "Sister");
            var villager = current.Single(item => item.name == "Villager");
            var third = VillageSurvivorSetup.Spawn("Assets/Game/Characters/NPC/Villager/Villager_Model_02.fbx",
                "Villager 02", controller, new Vector3(0, 0, 92));
            VillageSurvivorSetup.Set(route, "secondVillager", third);
            var points = new[] { new Vector3(-1.3f, .55f, 99.4f), new Vector3(1.3f, .55f, 99.4f), new Vector3(0, .55f, 100.9f) };
            var group = new[] { sister, villager, third };
            for (int i = 0; i < group.Length; i++)
            {
                if (!NavMesh.SamplePosition(points[i], out var floor, .9f, NavMesh.AllAreas))
                    throw new InvalidOperationException("Missing interior clinic NavMesh at " + points[i]);
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(floor.position, route.clinicTarget.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    throw new InvalidOperationException("Clinic interior cannot reach entrance from " + floor.position);
                var facing = new Vector3(0, floor.position.y, 100) - floor.position;
                group[i].transform.SetPositionAndRotation(floor.position, Quaternion.LookRotation(facing));
            }
        }

        private static void MoveRunners(int safeArea)
        {
            var runners = UnityEngine.Object.FindObjectsByType<RunnerBrain>(FindObjectsSortMode.None)
                .OrderBy(item => item.transform.position.z).ToArray();
            var spots = new[] { new Vector3(8, 0, 18), new Vector3(-12, 0, 29), new Vector3(9, 0, 29), new Vector3(-8, 0, 13) };
            for (int i = 0; i < runners.Length; i++)
            {
                var runner = runners[i];
                var agent = runner.GetComponent<NavMeshAgent>();
                agent.areaMask &= ~(1 << safeArea);
                if (!NavMesh.SamplePosition(spots[i], out var start, 2, agent.areaMask))
                    throw new InvalidOperationException("Missing village-side Runner NavMesh.");
                runner.transform.position = start.position;
                var serialized = new SerializedObject(runner);
                var waypoints = serialized.FindProperty("patrolPoints");
                for (int p = 0; p < waypoints.arraySize; p++)
                {
                    var point = (Transform)waypoints.GetArrayElementAtIndex(p).objectReferenceValue;
                    if (!NavMesh.SamplePosition(spots[i] + Vector3.forward * (p == 0 ? -2 : 2), out var floor, 2, agent.areaMask))
                        throw new InvalidOperationException("Missing village-side patrol point.");
                    point.position = floor.position;
                }
            }
        }
    }
}
