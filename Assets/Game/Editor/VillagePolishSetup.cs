using System;
using System.IO;
using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Mission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EchoesOfTheFog.Editor
{
    public static class VillagePolishSetup
    {
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            ProjectBackups.PreserveAsset(GameScenes.Village, "BeforeVillageBridgePolish");
            var route = UnityEngine.Object.FindFirstObjectByType<VillageRoute>();
            foreach (var model in UnityEngine.Object.FindObjectsByType<VillageSurvivor>(FindObjectsSortMode.None))
                RestoreClothing(model);
            ReplaceBridge(route);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static void RestoreClothing(VillageSurvivor survivor)
        {
            var animator = survivor.GetComponentInChildren<Animator>();
            string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(animator.gameObject);
            if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                path = AssetDatabase.GetAssetPath(animator.avatar);
            string directory = Path.GetDirectoryName(path).Replace('\\', '/');
            string folder = directory + "/" + Path.GetFileNameWithoutExtension(path) + "_Textures";
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (Directory.GetFiles(folder).All(file => file.EndsWith(".meta")))
                importer.ExtractTextures(folder);
            AssetDatabase.Refresh();
            var textures = AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            var diffuse = textures.Where(texture =>
                texture.name.IndexOf("diffuse", StringComparison.OrdinalIgnoreCase) >= 0 ||
                texture.name.IndexOf("basecolor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                texture.name.IndexOf("albedo", StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(texture => texture.name).ToArray();
            if (diffuse.Length == 0) throw new InvalidOperationException("No clothing color texture in " + path + ": " + string.Join(", ", textures.Select(t => t.name)));
            foreach (var renderer in survivor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var originals = renderer.sharedMaterials;
                for (int i = 0; i < originals.Length; i++)
                {
                    var original = originals[i];
                    string name = original.name;
                    var color = diffuse.FirstOrDefault(texture => texture.name.Contains("1001")) ?? diffuse[0];
                    var secondColor = diffuse.FirstOrDefault(texture => texture.name.Contains("1002")) ?? color;
                    string materialPath = folder + "/" + string.Concat(name.Select(c => char.IsLetterOrDigit(c) ? c : '_')) + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (material == null)
                    {
                        material = new Material(Shader.Find("Standard"));
                        AssetDatabase.CreateAsset(material, materialPath);
                    }
                    material.shader = Shader.Find("EchoesOfTheFog/Survivor Clothing");
                    material.SetTexture("_MainTex", color);
                    material.SetTexture("_SecondTex", secondColor);
                    material.SetFloat("_Cutoff", name.IndexOf("hair", StringComparison.OrdinalIgnoreCase) >= 0 ? .4f : 0);
                    EditorUtility.SetDirty(material);
                    originals[i] = material;
                    Debug.Log($"{survivor.name} / {name} / {color.name}");
                }
                renderer.sharedMaterials = originals;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        private static void ReplaceBridge(VillageRoute route)
        {
            if (route.bridgePivot.Find("Covered bridge art") != null) return;
            foreach (var renderer in route.bridgePivot.GetComponentsInChildren<MeshRenderer>())
                renderer.enabled = false;
            var wrapper = new GameObject("Covered bridge art").transform;
            wrapper.SetParent(route.bridgePivot, false);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/ThirdParty/Flooded_Grounds/Prefabs/Buildings/Bridge/BLD_Bridge_B.prefab");
            var bridge = (GameObject)PrefabUtility.InstantiatePrefab(source, wrapper);
            bridge.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            bridge.transform.localScale = Vector3.one;
            var renderers = bridge.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers.First().bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            if (bounds.size.x > bounds.size.z)
            {
                bridge.transform.localRotation = Quaternion.Euler(0, 90, 0);
                bounds = renderers.First().bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            }
            float scale = 12 / bounds.size.z;
            wrapper.localScale = new Vector3(5.1f / bounds.size.x, scale, scale);
            bounds = renderers.First().bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            wrapper.position += new Vector3(-bounds.center.x, -.48f - bounds.min.y, 40 - bounds.center.z);
            foreach (var collider in bridge.GetComponentsInChildren<Collider>()) collider.enabled = false;
            var checkpoint = GameObject.Find("Quarantine checkpoint").transform;
            checkpoint.position = new Vector3(0, .15f, 36.35f);
            route.bridgeBlocker.transform.position = new Vector3(0, 1.5f, 36.35f);
            foreach (var x in new[] { -4.2f, 4.2f })
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "Outer gate track support";
                post.transform.SetParent(checkpoint, false);
                post.transform.localPosition = new Vector3(x, 1.65f, 0);
                post.transform.localScale = new Vector3(.22f, 3.3f, .4f);
                post.GetComponent<Renderer>().sharedMaterial = checkpoint.Find("Gate track").GetComponent<Renderer>().sharedMaterial;
                post.GetComponent<Collider>().enabled = false;
            }
            route.generatorTarget.name = "Damaged electrical cabinet";
        }
    }
}
