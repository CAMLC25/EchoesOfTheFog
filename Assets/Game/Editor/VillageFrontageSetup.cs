using System;
using System.Linq;
using EchoesOfTheFog.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.Interaction;
using UnityEngine.AI;

namespace EchoesOfTheFog.Editor
{
    public static class VillageFrontageSetup
    {
        private const string Structures = "Buildings/Structures1/";

        public static void JoinBridgeToBanks()
        {
            const string backup = "BeforeVillageBridgeSeams";
            ProjectBackups.PreserveAsset(GameScenes.Village, backup);
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            var route = UnityEngine.Object.FindFirstObjectByType<VillageRoute>();
            var surface = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();
            ProjectBackups.PreserveAsset(AssetDatabase.GetAssetPath(surface.navMeshData), backup);
            var south = GameObject.Find("South bank").GetComponent<MeshFilter>();
            var north = GameObject.Find("North bank").GetComponent<MeshFilter>();
            var root = route.bridgeFloor.transform;
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();

            foreach (var bank in new[] { south, north })
            {
                int offset = vertices.Count;
                vertices.AddRange(bank.sharedMesh.vertices.Select(v => bank.transform.TransformPoint(v)));
                triangles.AddRange(bank.sharedMesh.triangles.Select(i => i + offset));
            }
            int southCount = south.sharedMesh.vertexCount;
            float southEdge = vertices.Take(southCount).Max(v => v.z);
            float northEdge = vertices.Skip(southCount).Min(v => v.z);
            var deckSouth = Enumerable.Range(0, southCount)
                .Where(i => Mathf.Abs(vertices[i].z - southEdge) < .01f && Mathf.Abs(vertices[i].x) <= 2.01f)
                .OrderBy(i => vertices[i].x).ToArray();
            var deckNorth = Enumerable.Range(southCount, vertices.Count - southCount)
                .Where(i => Mathf.Abs(vertices[i].z - northEdge) < .01f && Mathf.Abs(vertices[i].x) <= 2.01f)
                .OrderBy(i => vertices[i].x).ToArray();
            if (deckSouth.Length != 5 || deckNorth.Length != 5)
                throw new InvalidOperationException("The village banks need matching bridge edge vertices.");
            for (int i = 0; i < deckSouth.Length - 1; i++)
            {
                triangles.AddRange(new[] { deckSouth[i], deckNorth[i], deckSouth[i + 1],
                    deckSouth[i + 1], deckNorth[i], deckNorth[i + 1] });
            }
            if (route.bridgeFloor is BoxCollider oldDeck)
            {
                var art = route.bridgePivot.Find("Covered bridge art");
                art.position += Vector3.up * (vertices[deckSouth[2]].y - oldDeck.bounds.max.y);
                UnityEngine.Object.DestroyImmediate(oldDeck);
                root.localScale = Vector3.one;
                var renderer = root.GetComponent<MeshRenderer>();
                renderer.enabled = false;
            }
            var collision = root.GetComponent<MeshCollider>();
            if (!collision) collision = root.gameObject.AddComponent<MeshCollider>();
            const string path = "Assets/Game/Art/Village/Village bridge and banks collision.asset";
            ProjectBackups.PreserveAsset(path, backup);
            var mesh = new Mesh { name = "Village bridge and banks collision" };
            mesh.SetVertices(vertices.Select(v => root.InverseTransformPoint(v)).ToList());
            mesh.SetTriangles(triangles, 0);
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null) { AssetDatabase.CreateAsset(mesh, path); saved = mesh; }
            else
            {
                EditorUtility.CopySerialized(mesh, saved);
                EditorUtility.SetDirty(saved);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            collision.sharedMesh = null;
            collision.sharedMesh = saved;
            route.bridgeFloor = collision;
            south.GetComponent<MeshCollider>().enabled = false;
            north.GetComponent<MeshCollider>().enabled = false;
            foreach (string name in new[] { "South bridge approach", "North bridge approach" })
            {
                var approach = route.bridgePivot.Find(name);
                if (approach) approach.GetComponent<BoxCollider>().enabled = false;
            }
            // These masonry faces span the canal beneath the bridge. Keep their
            // colliders below the joined floor so a capsule cannot catch the lip.
            Physics.SyncTransforms();
            float deckY = Mathf.Min(vertices[deckSouth[2]].y, vertices[deckNorth[2]].y);
            foreach (var wall in UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
            {
                if (wall.name != "Canal retaining wall" && wall.name != "Canal retaining bank") continue;
                var bounds = wall.bounds;
                if (!wall.enabled || Mathf.Abs(bounds.center.x) > .1f || bounds.max.y <= deckY - .08f) continue;
                var size = wall.size;
                float trim = (bounds.max.y - deckY + .08f) / Mathf.Abs(wall.transform.lossyScale.y);
                wall.size = new Vector3(size.x, size.y - trim, size.z);
                wall.center -= Vector3.up * (trim * .5f);
            }
            VillageMovementPolish.RebakeNavigation();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void LowerClinic()
        {
            const string backup = "BeforeLoweringClinic";
            ProjectBackups.PreserveAsset(GameScenes.Village, backup);
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            var environment = GameObject.Find("Blackwood Village Environment").transform;
            var cabin = environment.Cast<Transform>().Single(item => item.name == "Cabin1" &&
                Mathf.Abs(item.position.x) < 8f && item.position.z > 95f);
            var ramp = GameObject.Find("Clinic entrance ramp").transform;
            var doorway = GameObject.Find("Clinic doorway navigation").GetComponent<NavMeshLink>();
            var terrain = environment.Find("North bank").GetComponent<Collider>();
            var inside = doorway.transform.TransformPoint(doorway.endPoint);
            var cabinCollider = cabin.GetComponent<MeshCollider>();
            float grade = FindClinicGrade(terrain, inside);
            if (!cabinCollider.Raycast(new Ray(inside + Vector3.up * .35f, Vector3.down), out var floor, 1.6f))
                throw new InvalidOperationException("Could not measure the clinic floor.");
            float delta = grade + .045f - floor.point.y;
            if (Mathf.Abs(delta) < .005f) return;
            cabin.position += Vector3.up * delta;
            PrefabUtility.RecordPrefabInstancePropertyModifications(cabin);

            foreach (string name in new[] { "TRẠM Y TẾ BLACKWOOD", "Medical cross vertical", "Medical cross horizontal", "Clinic interior supply table" })
            {
                var item = GameObject.Find(name).transform;
                item.position += Vector3.up * delta;
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }
            foreach (var item in UnityEngine.Object.FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None))
            {
                if (item.transform.position.z < 99 || item.transform.IsChildOf(GameObject.Find("Clinic interior supply table").transform)) continue;
                item.transform.position += Vector3.up * delta;
                PrefabUtility.RecordPrefabInstancePropertyModifications(item.transform);
            }

            Vector3 low = ramp.TransformPoint(new Vector3(0, .5f, -.5f));
            Vector3 high = ramp.TransformPoint(new Vector3(0, .5f, .5f));
            low.y = FindClinicGrade(terrain, low) - .02f;
            high.y += delta;
            var direction = high - low;
            var rotation = Quaternion.LookRotation(direction);
            ramp.SetPositionAndRotation((low + high) * .5f - rotation * Vector3.up * (.5f * ramp.localScale.y), rotation);
            var scale = ramp.localScale;
            scale.z = direction.magnitude;
            ramp.localScale = scale;

            var surface = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();
            ProjectBackups.PreserveAsset(AssetDatabase.GetAssetPath(surface.navMeshData), backup);
            VillageMovementPolish.RebakeNavigation();
            doorway.startPoint = ClinicNavPoint(doorway.transform.TransformPoint(doorway.startPoint), terrain);
            doorway.endPoint = ClinicNavPoint(inside, terrain);
            doorway.startPoint = doorway.transform.InverseTransformPoint(doorway.startPoint);
            doorway.endPoint = doorway.transform.InverseTransformPoint(doorway.endPoint);
            doorway.UpdateLink();
            foreach (var survivor in UnityEngine.Object.FindObjectsByType<VillageSurvivor>(FindObjectsSortMode.None))
            {
                survivor.transform.position = ClinicNavPoint(survivor.transform.position, terrain);
                PrefabUtility.RecordPrefabInstancePropertyModifications(survivor.transform);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static float FindClinicGrade(Collider terrain, Vector3 point)
        {
            if (!terrain.Raycast(new Ray(point + Vector3.up * 3, Vector3.down), out var hit, 6))
                throw new InvalidOperationException("Missing ground at clinic: " + point);
            return hit.point.y;
        }

        private static Vector3 ClinicNavPoint(Vector3 point, Collider terrain)
        {
            point.y = FindClinicGrade(terrain, point) + .08f;
            int clinicArea = 1 << NavMesh.GetAreaFromName("Clinic Safe Bank");
            if (!NavMesh.SamplePosition(point, out var hit, .65f, clinicArea))
                throw new InvalidOperationException("Missing clinic NavMesh near " + point);
            return hit.position;
        }

        public static void ApplyGroundContacts()
        {
            ProjectBackups.PreserveAsset(GameScenes.Village, "BeforeVillageGroundContacts");
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            var route = UnityEngine.Object.FindFirstObjectByType<VillageRoute>();
            var environment = GameObject.Find("Blackwood Village Environment").transform;
            foreach (Transform house in environment)
            {
                if (house.name is not ("Cabin1" or "Cabin1_DM") || Mathf.Abs(house.position.x) < 8f) continue;
                var position = house.localPosition;
                position.y = -.65f;
                house.localPosition = position;
                PrefabUtility.RecordPrefabInstancePropertyModifications(house);
            }
            foreach (var bed in environment.GetComponentsInChildren<Transform>().Where(item => item.name == "Stone planting bed"))
                SetPlanterCollision(bed);

            Physics.SyncTransforms();
            var deck = route.bridgeFloor.bounds;
            FitBridgeApproach(route, environment.Find("South bank").GetComponent<Collider>(), deck, -1);
            FitBridgeApproach(route, environment.Find("North bank").GetComponent<Collider>(), deck, 1);
            var surface = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();
            ProjectBackups.PreserveAsset(AssetDatabase.GetAssetPath(surface.navMeshData), "BeforeVillageGroundContacts");
            VillageMovementPolish.RebakeNavigation();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static void FitBridgeApproach(VillageRoute route, Collider bank, Bounds deck, int side)
        {
            string name = side < 0 ? "South bridge approach" : "North bridge approach";
            var approach = route.bridgePivot.Find(name)?.GetComponent<BoxCollider>();
            if (approach == null)
            {
                approach = new GameObject(name).AddComponent<BoxCollider>();
                approach.transform.SetParent(route.bridgePivot, false);
            }
            float edge = deck.center.z + side * deck.extents.z;
            float outer = edge + side * 1.2f;
            float inner = edge - side * .18f;
            if (!bank.Raycast(new Ray(new Vector3(deck.center.x, deck.max.y + 2, outer), Vector3.down), out var ground, 4f))
                throw new InvalidOperationException("Missing bank surface for " + name);
            var low = new Vector3(deck.center.x, ground.point.y - .035f, outer);
            var high = new Vector3(deck.center.x, deck.max.y + .008f, inner);
            var direction = high - low;
            if (direction.z < 0) direction = -direction;
            var rotation = Quaternion.LookRotation(direction, Vector3.up);
            const float thickness = .12f;
            approach.transform.SetPositionAndRotation((low + high) * .5f - rotation * Vector3.up * (thickness * .5f), rotation);
            approach.size = new Vector3(deck.size.x - .1f, thickness, direction.magnitude);
        }

        private static void SetPlanterCollision(Transform bed)
        {
            foreach (var collider in bed.GetComponentsInChildren<Collider>())
                if (collider.transform != bed) collider.enabled = false;
            var blocker = bed.GetComponent<BoxCollider>();
            if (blocker == null) blocker = bed.gameObject.AddComponent<BoxCollider>();
            blocker.center = new Vector3(0, .16f, 0);
            blocker.size = new Vector3(1.35f, .34f, 2.45f);
            bed.gameObject.layer = LayerMask.NameToLayer("NoStep");
        }

        [MenuItem("Tools/Echoes of the Fog/Refine Blackwood Frontage")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ProjectBackups.PreserveAsset(GameScenes.Village, "BeforeVillageFrontage");
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            var environment = GameObject.Find("Blackwood Village Environment").transform;
            var existing = environment.Find("Blackwood street frontage");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var frontage = Group(environment, "Blackwood street frontage");
            var entrance = Group(frontage, "Entrance boundary");
            var yards = Group(frontage, "Residential front yards");
            var arch = environment.Find("Struct_Fence1_Gate_A");
            var archBounds = BoundsOf(arch.gameObject);
            AddBoundary(environment, entrance, archBounds);

            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Village/Village bank stone.mat");
            var soil = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/ForestEntryStudy/Materials/ForestFloor.mat");
            var oldDressing = environment.Cast<Transform>().Where(item => item.name.StartsWith("DecoBush_", StringComparison.Ordinal) ||
                item.name == "Struct_Fence1_Mid_B").ToArray();
            foreach (var item in oldDressing)
            {
                if (!item.gameObject.activeSelf) continue;
                var center = BoundsOf(item.gameObject).center;
                if (Mathf.Abs(center.x) >= 7 && Mathf.Abs(center.x) <= 11 && center.z >= 8 && center.z <= 86)
                    item.gameObject.SetActive(false);
            }

            foreach (var house in environment.Cast<Transform>().Where(item => item.name == "Cabin1" || item.name == "Cabin1_DM"))
            {
                var bounds = BoundsOf(house.gameObject);
                if (Mathf.Abs(bounds.center.x) < 10 || bounds.center.z > 87) continue;
                float side = Mathf.Sign(bounds.center.x);
                // Align the residential setbacks. The clinic and quest props keep their authored positions.
                house.position += Vector3.right * (side * 14.5f - bounds.center.x);
                bounds = BoundsOf(house.gameObject);
                float porch = side < 0 ? bounds.max.x : bounds.min.x;
                float yardEdge = porch - side * 1.15f;
                foreach (float end in new[] { -1f, 1f })
                    AddPlanter(yards, new Vector3(yardEdge, 0, bounds.center.z + end * 3.1f), stone, soil, end > 0);
            }

            VillageMovementPolish.RebakeNavigation();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static void AddBoundary(Transform environment, Transform parent, Bounds arch)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                var boundary = environment.Cast<Transform>().Where(item => item.name == "Struct_Fence1_Mid_A")
                    .Select(item => BoundsOf(item.gameObject)).Where(bounds => Mathf.Sign(bounds.center.x) == side)
                    .OrderBy(bounds => bounds.center.z).First();
                float start = side < 0 ? arch.min.x + .24f : arch.max.x - .24f;
                float end = boundary.center.x;
                const int sections = 5;
                float step = (end - start) / sections;
                for (int i = 0; i < sections; i++)
                {
                    float x = start + (i + .5f) * step;
                    AddFence(parent, new Vector3(x, 0, arch.center.z), 0, Mathf.Abs(step) + .04f);
                    var post = Place(parent, Structures + "Struct_Fence1_Column_A", new Vector3(x + .5f * step, 0, arch.center.z), 0, .69f);
                    var postCenter = new Vector3(x + .5f * step, 0, arch.center.z);
                    var postScale = post.transform.localScale;
                    postScale.y *= 1.22f / BoundsOf(post).size.y;
                    post.transform.localScale = postScale;
                    CenterOnGrade(post, postCenter);
                }

                float depth = boundary.min.z - arch.center.z;
                if (depth > .15f)
                    AddFence(parent, new Vector3(end, 0, arch.center.z + depth * .5f), 90, depth + .16f);
            }
        }

        private static void AddFence(Transform parent, Vector3 center, float yaw, float length)
        {
            var segment = Place(parent, Structures + "Struct_Fence1_Mid_A", center, yaw, .69f);
            var bounds = BoundsOf(segment);
            bool spansX = Mathf.Approximately(yaw, 0);
            var scale = segment.transform.localScale;
            scale.x *= length / (spansX ? bounds.size.x : bounds.size.z);
            segment.transform.localScale = scale;
            CenterOnGrade(segment, center);
        }

        private static void AddPlanter(Transform parent, Vector3 center, Material stone, Material soil, bool alternate)
        {
            var bed = Group(parent, "Stone planting bed");
            bed.position = center;
            var navigation = bed.gameObject.AddComponent<NavMeshModifier>();
            navigation.overrideArea = true;
            navigation.area = 1; // Not Walkable
            const float width = 1.35f, length = 2.45f, rim = .13f;
            Box(bed, "Soil", new Vector3(0, .13f, 0), new Vector3(width - rim, .26f, length - rim), soil);
            foreach (float side in new[] { -1f, 1f })
            {
                Box(bed, "Stone side", new Vector3(side * (width - rim) / 2, .17f, 0), new Vector3(rim, .34f, length), stone);
                Box(bed, "Stone end", new Vector3(0, .17f, side * (length - rim) / 2), new Vector3(width - 2 * rim, .34f, rim), stone);
            }
            var first = Place(bed, "Nature/Bushes/DecoBush_" + (alternate ? "A" : "C"), center + new Vector3(0, .24f, -.42f), 17, .21f);
            var second = Place(bed, "Nature/Bushes/DecoBush_" + (alternate ? "D" : "B"), center + new Vector3(0, .24f, .48f), 133, .18f);
            foreach (var bush in new[] { first, second })
            {
                var bounds = BoundsOf(bush);
                float fit = Mathf.Min(1, 1.18f / bounds.size.x, 1.32f / bounds.size.z);
                bush.transform.localScale *= fit;
                CenterOnGrade(bush, new Vector3(bounds.center.x, .23f, bounds.center.z));
            }
            foreach (var collider in first.GetComponentsInChildren<Collider>().Concat(second.GetComponentsInChildren<Collider>()))
                collider.enabled = false;
            SetPlanterCollision(bed);
        }

        private static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static void Box(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = localPosition;
            item.transform.localScale = size;
            item.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static GameObject Place(Transform parent, string path, Vector3 center, float yaw, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/ThirdParty/Flooded_Grounds/Prefabs/" + path + ".prefab");
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            item.transform.SetPositionAndRotation(center, Quaternion.Euler(0, yaw, 0));
            item.transform.localScale = Vector3.one * scale;
            CenterOnGrade(item, center);
            return item;
        }

        private static void CenterOnGrade(GameObject item, Vector3 center)
        {
            var bounds = BoundsOf(item);
            item.transform.position += center - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        private static Bounds BoundsOf(GameObject item)
        {
            var meshes = item.GetComponentsInChildren<MeshRenderer>();
            var bounds = meshes[0].bounds;
            foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
            return bounds;
        }
    }
}
