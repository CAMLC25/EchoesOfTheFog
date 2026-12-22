using System;
using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Interaction;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EchoesOfTheFog.Editor
{
    public static class ForestRoutePolish
    {
        private const string Backup = "BeforeForestRoutePolish";
        private const string Art = "Assets/Game/Art/ForestEntryStudy/";

        public static void PlaceGroundWeapon()
        {
            ProjectBackups.PreserveAsset(GameScenes.Forest, "BeforeGroundWeaponPlacement");
            var scene = EditorSceneManager.OpenScene(GameScenes.Forest);
            var ground = GameObject.Find("Forest floor - sculpted banks and earth trail").GetComponent<MeshCollider>();
            Physics.SyncTransforms();
            GroundWeapon(ground);
            EditorSceneManager.SaveScene(scene);
        }

        public static void ApplyCrossing()
        {
            const string backup = "BeforeForestSprintFix";
            ProjectBackups.PreserveAsset(GameScenes.Forest, backup);
            ProjectBackups.PreserveAsset(Art + "Level01_Forest_NavMesh.asset", backup);
            ProjectBackups.PreserveAsset(Art + "Meshes/Level01 crossing banks.asset", backup);
            var scene = EditorSceneManager.OpenScene(GameScenes.Forest);
            var ground = GameObject.Find("Forest floor - sculpted banks and earth trail").GetComponent<MeshCollider>();
            var environment = ground.transform.parent.parent;
            var crossing = environment.Find("02_Timber_Crossing");
            var deck = crossing.Find("Struct_WoodPath_A");
            var bounds = RenderBounds(deck);
            Physics.SyncTransforms();
            var south = new Vector3(bounds.center.x, 0, bounds.min.z - 4f);
            var north = new Vector3(bounds.center.x, 0, bounds.max.z + 4f);
            float deckY = (HeightAt(ground, south) + HeightAt(ground, north)) * .5f;

            deck.position += Vector3.up * (deckY - bounds.max.y);
            PrefabUtility.RecordPrefabInstancePropertyModifications(deck);
            const float thickness = .18f;
            var floor = crossing.Find("Timber deck collider").GetComponent<BoxCollider>();
            floor.transform.position = new Vector3(bounds.center.x, deckY - thickness * .5f, bounds.center.z);
            floor.size = new Vector3(bounds.size.x - .16f, thickness, bounds.size.z);
            floor.enabled = false;

            ShapeCrossingBanks(ground, bounds, deckY);
            JoinBridgeCollision(ground, bounds, deckY);
            SetCreekSurface(ground.transform.parent.Find("Shallow runoff creek"));
            Physics.SyncTransforms();

            foreach (Transform post in crossing)
            {
                if (!post.name.StartsWith("Struct_Fence1_Column", StringComparison.Ordinal)) continue;
                var scale = post.localScale;
                scale.y = scale.x * .46f;
                post.localScale = scale;
                Ground(post, ground, .05f);
            }
            AddTimberSupports(crossing, bounds, deckY);

            BakeNavigation(environment);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static float CreekCenter(float x) => 14f + Mathf.Sin(x * .1f) * 1.1f;

        private static void ShapeCrossingBanks(MeshCollider ground, Bounds deck, float deckY)
        {
            var source = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "Meshes/ForestFloor.asset");
            var mesh = Object.Instantiate(source);
            mesh.name = "Forest floor with crossing banks";
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 v = vertices[i];
                float creekOffset = Mathf.Abs(v.z - CreekCenter(v.x));
                float bedWeight = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.25f, 3.1f, creekOffset));
                float creekWidth = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(23f, 32f, Mathf.Abs(v.x)));
                v.y = Mathf.Lerp(v.y, -.83f + Mathf.Min(1.4f, creekOffset) * .15f, bedWeight * creekWidth);

                float approach = v.z < deck.center.z ? deck.min.z : deck.max.z;
                float fromEdge = Mathf.Abs(v.z - approach);
                float pathWidth = 1f - Mathf.SmoothStep(0, 1,
                    Mathf.InverseLerp(deck.extents.x - .1f, deck.extents.x + 2.3f, Mathf.Abs(v.x - deck.center.x)));
                float apron = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.85f, 3.2f, fromEdge));
                v.y = Mathf.Lerp(v.y, deckY - .025f, apron * pathWidth);
                vertices[i] = v;
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh = SaveGenerated(mesh, Art + "Meshes/Level01 crossing banks.asset");
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.sharedMesh = null;
            ground.sharedMesh = mesh;
        }

        private static void JoinBridgeCollision(MeshCollider ground, Bounds deck, float deckY)
        {
            // Bake the deck and approaches into one collider. A capsule travelling at
            // sprint speed can ride up the exposed edge of a separate deck box.
            var bank = ground.sharedMesh;
            var original = bank.vertices;
            var xs = original.Select(v => v.x).Distinct().ToList();
            var zs = original.Select(v => v.z).Distinct().ToList();
            int sourceWidth = xs.Count;
            int sourceLength = zs.Count;
            float minX = xs[0], minZ = zs[0];
            float left = deck.min.x + .08f, right = deck.max.x - .08f;
            xs.AddRange(new[] { left - .22f, left, right, right + .22f });
            zs.AddRange(new[] { deck.min.z - 2f, deck.min.z - .95f, deck.max.z + .95f, deck.max.z + 2f });
            xs = xs.Distinct().OrderBy(x => x).ToList();
            zs = zs.Distinct().OrderBy(z => z).ToList();
            var vertices = new Vector3[xs.Count * zs.Count];
            var triangles = new int[(xs.Count - 1) * (zs.Count - 1) * 6];
            int index = 0;
            for (int z = 0; z < zs.Count; z++)
            for (int x = 0; x < xs.Count; x++)
            {
                var point = new Vector3(xs[x], 0, zs[z]);
                float u = point.x - minX, w = point.z - minZ;
                int col = Mathf.Min(Mathf.FloorToInt(u), sourceWidth - 2);
                int row = Mathf.Min(Mathf.FloorToInt(w), sourceLength - 2);
                u -= col;
                w -= row;
                int cell = row * sourceWidth + col;
                float a = original[cell].y, b = original[cell + 1].y;
                float c = original[cell + sourceWidth].y, d = original[cell + sourceWidth + 1].y;
                float y = u + w <= 1 ? a + u * (b - a) + w * (c - a)
                    : d + (1 - u) * (c - d) + (1 - w) * (b - d);
                float sideDistance = Mathf.Max(left - point.x, point.x - right);
                float endDistance = Mathf.Max(deck.min.z - point.z, point.z - deck.max.z);
                float side = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .22f, sideDistance));
                float approach = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.95f, 2f, endDistance));
                point.y = Mathf.Lerp(y, deckY, side * approach);
                int v = z * xs.Count + x;
                vertices[v] = point;
                if (x == xs.Count - 1 || z == zs.Count - 1) continue;
                triangles[index++] = v;
                triangles[index++] = v + xs.Count;
                triangles[index++] = v + 1;
                triangles[index++] = v + 1;
                triangles[index++] = v + xs.Count;
                triangles[index++] = v + xs.Count + 1;
            }
            var mesh = new Mesh { name = "Level01 crossing collision", vertices = vertices, triangles = triangles };
            ground.sharedMesh = null;
            ground.sharedMesh = SaveGenerated(mesh, Art + "Meshes/Level01 crossing collision.asset");
        }

        private static void SetCreekSurface(Transform water)
        {
            const int segments = 116;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i <= segments; i++)
            {
                float x = -29f + i * .5f;
                float center = CreekCenter(x);
                float width = 2.65f + .25f * Mathf.Sin(x * .67f);
                int v = i * 2;
                vertices[v] = new Vector3(x, 0, center - width);
                vertices[v + 1] = new Vector3(x, 0, center + width);
                uv[v] = new Vector2(x, 0);
                uv[v + 1] = new Vector2(x, 1);
                if (i == segments) continue;
                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 2;
                triangles[t + 4] = v + 1;
                triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = "Forest creek surface", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            water.GetComponent<MeshFilter>().sharedMesh = SaveGenerated(mesh, Art + "Meshes/Level01 creek surface.asset");
            water.position = new Vector3(0, -.35f, 0);

            const string path = Art + "Materials/Forest creek current.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("EchoesOfTheFog/Forest Creek"));
                AssetDatabase.CreateAsset(material, path);
            }
            water.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void AddTimberSupports(Transform crossing, Bounds deck, float deckY)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Village/Weathered bridge wood.mat");
            // Provide continuous backing under the broken sections of the original planks.
            const int plankCount = 19;
            float spacing = (deck.size.z - .55f) / plankCount;
            for (int i = 0; i < plankCount; i++)
                SetBeam(crossing, "Deck backing plank " + i,
                    new Vector3(deck.center.x + .05f * Mathf.Sin(i * 2.4f), deckY - .113f,
                        deck.center.z + (i - (plankCount - 1) * .5f) * spacing),
                    new Vector3(deck.size.x - .39f + .08f * Mathf.Sin(i * 4.2f), .075f, spacing - .028f), material);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = deck.center.x + side * (deck.extents.x - .44f);
                SetBeam(crossing, "Deck stringer " + side, new Vector3(x, deckY - .26f, deck.center.z),
                    new Vector3(.20f, .28f, deck.size.z - .2f), material);
                foreach (float z in new[] { deck.center.z - 1.55f, deck.center.z + 1.55f })
                    SetBeam(crossing, $"Timber pier {side} {z:F1}", new Vector3(x, deckY - .64f, z),
                        new Vector3(.26f, 1.05f, .27f), material);
            }
        }

        private static void SetBeam(Transform crossing, string name, Vector3 position, Vector3 size, Material material)
        {
            var existing = crossing.Find(name);
            var beam = existing ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = name;
            beam.transform.SetParent(crossing, false);
            beam.transform.position = position;
            beam.transform.localScale = size;
            beam.GetComponent<Renderer>().sharedMaterial = material;
            var collider = beam.GetComponent<Collider>();
            if (collider) Object.DestroyImmediate(collider);
        }

        public static void Apply()
        {
            ProjectBackups.PreserveAsset(GameScenes.MainMenu, Backup);
            var menu = EditorSceneManager.OpenScene(GameScenes.MainMenu);
            var back = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(button => button.name == "SkipStoryButton" || button.name == "StoryBackButton");
            back.name = "StoryBackButton";
            back.GetComponentsInChildren<TMP_Text>(true).Single(label => label.name == "Button caption").text = "TRỞ VỀ";
            EditorSceneManager.SaveScene(menu);

            ProjectBackups.PreserveAsset(GameScenes.Forest, Backup);
            var forest = EditorSceneManager.OpenScene(GameScenes.Forest);
            var ground = GameObject.Find("Forest floor - sculpted banks and earth trail").GetComponent<MeshCollider>();
            var environment = ground.transform.parent.parent;
            var hills = EncloseForest(environment, ground);
            Physics.SyncTransforms();

            var trees = environment.Find("04_Trees_Framing_The_Trail");
            foreach (Transform tree in trees)
            {
                var trunk = tree.GetComponent<CapsuleCollider>();
                if (!trunk) trunk = tree.gameObject.AddComponent<CapsuleCollider>();
                var filter = tree.GetComponentInChildren<MeshFilter>();
                var mesh = filter.sharedMesh;
                var vertices = mesh.vertices;
                float bottom = mesh.bounds.min.y;
                var baseVertices = vertices.Where(v => v.y <= bottom + mesh.bounds.size.y * .08f).ToArray();
                var baseBounds = new Bounds(baseVertices[0], Vector3.zero);
                foreach (var vertex in baseVertices) baseBounds.Encapsulate(vertex);
                var foot = filter.transform.TransformPoint(new Vector3(baseBounds.center.x, bottom, baseBounds.center.z));
                var ray = new Ray(new Vector3(foot.x, 30, foot.z), Vector3.down);
                float y = HeightAt(ground, foot);
                if (hills.Raycast(ray, out var hill, 60)) y = Mathf.Max(y, hill.point.y);
                tree.position += Vector3.up * (y - foot.y - .06f);

                var scale = tree.lossyScale;
                float radius = Mathf.Clamp(Mathf.Min(baseBounds.size.x, baseBounds.size.z) *
                    Mathf.Abs(filter.transform.lossyScale.x) * .36f, .19f, .45f);
                const float trunkHeight = 3f;
                trunk.radius = radius / Mathf.Abs(scale.x);
                trunk.height = trunkHeight / Mathf.Abs(scale.y);
                trunk.center = tree.InverseTransformPoint(new Vector3(foot.x, y + trunkHeight * .5f - .12f, foot.z));
                PrefabUtility.RecordPrefabInstancePropertyModifications(tree);
                PrefabUtility.RecordPrefabInstancePropertyModifications(trunk);
            }

            foreach (Transform item in environment.Find("05_Undergrowth_And_Rocks"))
            {
                bool rock = item.name.StartsWith("CobbleRock_", StringComparison.Ordinal);
                Ground(item, ground, rock ? .05f : .025f);
                if (rock)
                {
                    var filter = HighestDetailMesh(item);
                    var collider = filter.GetComponent<MeshCollider>();
                    if (!collider) collider = filter.gameObject.AddComponent<MeshCollider>();
                    collider.sharedMesh = filter.sharedMesh;
                }
            }

            var crossing = environment.Find("02_Timber_Crossing");
            foreach (Transform item in crossing)
            {
                if (item.name.StartsWith("Struct_Fence1_Column", StringComparison.Ordinal))
                    Ground(item, ground, .05f);
            }
            GroundLamp(crossing, ground, "Crossing lantern");

            var entrance = environment.Find("03_Blackwood_Entrance");
            foreach (Transform item in entrance)
            {
                if (item.name.StartsWith("Struct_Fence1_", StringComparison.Ordinal) ||
                    item.name.StartsWith("Cabin1", StringComparison.Ordinal))
                    Ground(item, ground, .06f);
            }
            GroundLamp(entrance, ground, "Gate beacon");
            GroundLamp(entrance, ground, "Gate companion lantern");
            AddGateSign(entrance);
            GroundSupplies(ground);
            BakeNavigation(environment);
            EditorSceneManager.SaveScene(forest);
            AssetDatabase.SaveAssets();
        }

        private static MeshFilter HighestDetailMesh(Transform item)
        {
            var lod = item.GetComponent<LODGroup>();
            if (lod) return lod.GetLODs()[0].renderers[0].GetComponent<MeshFilter>();
            return item.GetComponentInChildren<MeshFilter>();
        }

        private static Bounds RenderBounds(Transform item)
        {
            var lod = item.GetComponent<LODGroup>();
            var renderers = lod ? lod.GetLODs()[0].renderers : item.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static float HeightAt(MeshCollider ground, Vector3 point)
        {
            if (ground.Raycast(new Ray(new Vector3(point.x, 30, point.z), Vector3.down), out var hit, 60))
                return hit.point.y;
            throw new InvalidOperationException($"Forest ground missing at {point}.");
        }

        private static float Ground(Transform item, MeshCollider ground, float embed)
        {
            var bounds = RenderBounds(item);
            float y = HeightAt(ground, bounds.center);
            // Seat wide objects at their lowest support point so the uphill side sinks into the earth.
            foreach (float x in new[] { -.33f, .33f })
            foreach (float z in new[] { -.33f, .33f })
                y = Mathf.Min(y, HeightAt(ground, bounds.center + new Vector3(bounds.size.x * x, 0, bounds.size.z * z)));
            float delta = y - bounds.min.y - embed;
            item.position += Vector3.up * delta;
            PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            return delta;
        }

        private static void GroundLamp(Transform parent, MeshCollider ground, string name)
        {
            var post = parent.Find(name + " post");
            var lamp = parent.Find(name);
            float delta = Ground(post, ground, .04f);
            lamp.position += Vector3.up * delta;
            PrefabUtility.RecordPrefabInstancePropertyModifications(lamp);
        }

        private static void AddGateSign(Transform entrance)
        {
            var arch = entrance.Find("Struct_Fence1_Gate_A");
            var bounds = RenderBounds(arch);
            var sign = entrance.Find("BLACKWOOD");
            var label = sign ? sign.GetComponent<TextMeshPro>() : new GameObject("BLACKWOOD").AddComponent<TextMeshPro>();
            label.transform.SetParent(entrance, false);
            label.transform.SetPositionAndRotation(new Vector3(bounds.center.x, bounds.max.y - .82f, bounds.min.z - .06f),
                Quaternion.identity);
            label.font = MainMenuTypography.GetFontAsset();
            label.text = "BLACKWOOD";
            label.fontSize = 3;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(3.6f, 1);
            label.color = new Color(.88f, .88f, .73f);
        }

        private static void GroundSupplies(MeshCollider ground)
        {
            GroundWeapon(ground);
            var table = GameObject.Find("Gate supply table").transform;
            float tableDelta = Ground(table, ground, .04f);
            foreach (var pickup in table.parent.GetComponentsInChildren<SupplyPickup>())
            {
                var offset = pickup.transform.position - table.position;
                if (Mathf.Abs(offset.x) > 1.5f || Mathf.Abs(offset.z) > 1f || pickup.transform.IsChildOf(table)) continue;
                pickup.transform.position += Vector3.up * tableDelta;
                PrefabUtility.RecordPrefabInstancePropertyModifications(pickup.transform);
            }
        }

        private static void GroundWeapon(MeshCollider ground)
        {
            var opening = GameObject.Find("Forest opening objective").transform;
            var weapon = opening.GetComponentInChildren<WeaponPickup>();
            Vector3 location = GameObject.Find("Crossing lantern post").transform.position + new Vector3(.8f, 0, -.7f);
            location.y = HeightAt(ground, location);
            weapon.transform.SetPositionAndRotation(location, Quaternion.Euler(0, -28, 0));
            weapon.transform.position += Vector3.up * (location.y - RenderBounds(weapon.transform).min.y + .018f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(weapon.transform);

            var stand = GameObject.Find("Field supply caches").transform.Find("Abandoned equipment case");
            if (stand) stand.gameObject.SetActive(false);
            var obstacle = opening.Find("Supply table navigation obstacle");
            if (obstacle) obstacle.gameObject.SetActive(false);
        }

        private static MeshCollider EncloseForest(Transform environment, MeshCollider ground)
        {
            var perimeter = environment.Find("Forest perimeter landscape");
            if (!perimeter)
            {
                perimeter = new GameObject("Forest perimeter landscape").transform;
                perimeter.SetParent(environment, false);
            }
            var filter = perimeter.GetComponent<MeshFilter>();
            if (!filter) filter = perimeter.gameObject.AddComponent<MeshFilter>();
            var renderer = perimeter.GetComponent<MeshRenderer>();
            if (!renderer) renderer = perimeter.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ground.GetComponent<MeshRenderer>().sharedMaterial;

            // The lower rim intersects the original banks. The shaded hills rise before the
            // gameplay boundary and extend well beyond the fog distance.
            const int columns = 121, rows = 121;
            var vertices = new Vector3[columns * rows];
            var triangles = new int[(columns - 1) * (rows - 1) * 6];
            var colors = new Color[vertices.Length];
            int index = 0;
            for (int z = 0; z < rows; z++)
            for (int x = 0; x < columns; x++)
            {
                float wx = (x - 60) * 2f, wz = (z - 60) * 2f + 25f;
                float edge = Mathf.Max(Mathf.Abs(wx) - 19f, Mathf.Max(-30f - wz, wz - 78f));
                float noise = Mathf.PerlinNoise(wx * .061f + 34f, wz * .045f + 30f);
                float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 23f, edge));
                int v = z * columns + x;
                vertices[v] = new Vector3(wx, -1.6f + rise * (8f + 8f * noise), wz);
                colors[v] = Color.black;
                if (x == columns - 1 || z == rows - 1) continue;
                triangles[index++] = v;
                triangles[index++] = v + columns;
                triangles[index++] = v + 1;
                triangles[index++] = v + 1;
                triangles[index++] = v + columns;
                triangles[index++] = v + columns + 1;
            }
            var mesh = new Mesh { name = "Forest perimeter hills", vertices = vertices, triangles = triangles, colors = colors };
            mesh.RecalculateNormals();
            mesh.uv = vertices.Select(v => new Vector2(v.x, v.z)).ToArray();
            mesh.RecalculateTangents();
            filter.sharedMesh = SaveGenerated(mesh, Art + "Meshes/Forest perimeter hills.asset");
            var collider = perimeter.GetComponent<MeshCollider>();
            if (!collider) collider = perimeter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = null;
            collider.sharedMesh = filter.sharedMesh;

            AddBoundary(perimeter, "West boundary", new Vector3(-37, 5, 24), new Vector3(1, 24, 140));
            AddBoundary(perimeter, "East boundary", new Vector3(37, 5, 24), new Vector3(1, 24, 140));
            AddBoundary(perimeter, "South boundary", new Vector3(0, 5, -40), new Vector3(75, 24, 1));
            AddBoundary(perimeter, "North boundary", new Vector3(0, 5, 92), new Vector3(75, 24, 1));
            RenderSettings.fogStartDistance = 25;
            RenderSettings.fogEndDistance = 88;
            return collider;
        }

        private static void AddBoundary(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var existing = parent.Find(name);
            var box = existing ? existing.GetComponent<BoxCollider>() : new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(parent, false);
            box.transform.position = position;
            box.size = size;
        }

        private static void BakeNavigation(Transform environment)
        {
            Physics.SyncTransforms();
            var surface = environment.GetComponentInChildren<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.center = new Vector3(0, 4, 26);
            surface.size = new Vector3(74, 20, 132);
            surface.BuildNavMesh();
            if (!surface.navMeshData) throw new InvalidOperationException("Forest NavMesh bake failed.");
            surface.RemoveData();
            surface.navMeshData.name = "Level01_Forest_NavMesh";
            surface.navMeshData = SaveGenerated(surface.navMeshData, Art + "Level01_Forest_NavMesh.asset");
            surface.AddData();

            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(GameObject.Find("PlayerStart").transform.position, out var start, 3, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(GameObject.Find("VillageEntrance").transform.position, out var gate, 3, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(start.position, gate.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException("Forest NavMesh no longer connects the start to the village gate.");
        }

        private static T SaveGenerated<T>(T asset, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!existing)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }
            EditorUtility.CopySerialized(asset, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(asset);
            return existing;
        }
    }
}
