using System;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Enemy;
using EchoesOfTheFog.Player;
using EchoesOfTheFog.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace EchoesOfTheFog.Editor
{
    public static class GameAudioSetup
    {
        private const string Backup = "BeforeGameplayAudio";
        private const string Ambience = "Ambience/FloodedGrounds/";

        public static void Apply()
        {
            ConfigurePrefab("Assets/Game/Prefabs/Player/PlayerCapsule.prefab", ConfigurePlayer);
            ConfigurePrefab("Assets/Game/Prefabs/Enemies/Runner.prefab", root => ConfigureEnemy(root, 1f));
            ConfigurePrefab("Assets/Game/Prefabs/Enemies/Tanker.prefab", root => ConfigureEnemy(root, .82f));
            foreach (string path in new[] { GameScenes.MainMenu, GameScenes.Forest, GameScenes.Village })
            {
                ProjectBackups.PreserveAsset(path, Backup);
                var scene = EditorSceneManager.OpenScene(path);
                var root = GameObject.Find("Game Audio");
                if (!root) root = new GameObject("Game Audio");
                var source = MakeSource(root.transform, "UI sounds", 0, 1);
                source.ignoreListenerPause = true;
                foreach (var button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var sound = EnsureComponent<MenuButtonSound>(button.gameObject);
                    Set(sound, ("source", source), ("hover", Clip("UI/hover.wav")), ("click", Clip(ButtonClip(button.name))));
                }
                if (path == GameScenes.MainMenu)
                    Loop(root.transform, "Title ambience", "Background.mp3", .37f);
                else
                {
                    Loop(root.transform, "Wind ambience", "Wind.mp3", path == GameScenes.Forest ? .30f : .21f);
                    if (path == GameScenes.Forest) Loop(root.transform, "Leaves ambience", "LeafRustle.mp3", .23f);
                    var river = MakeSource(root.transform, "Water ambience", 1, 19);
                    var location = GameObject.Find(path == GameScenes.Forest ? "Crossing" : "Canal water - hazardous");
                    if (location == null) throw new InvalidOperationException("Missing water location in " + path);
                    river.transform.position = location.transform.position;
                    river.clip = Clip(Ambience + "Water.mp3");
                    river.volume = .38f;
                    river.loop = river.playOnAwake = true;
                }
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        private static string ButtonClip(string name)
        {
            if (name.StartsWith("Cancel", StringComparison.Ordinal) || name.Contains("Back")) return "UI/back.wav";
            if (name.StartsWith("Confirm", StringComparison.Ordinal) || name.Contains("Continue")) return "UI/confirm.wav";
            return "UI/click.wav";
        }

        private static void ConfigurePlayer(GameObject actor)
        {
            var sound = EnsureComponent<PlayerSound>(actor);
            Set(sound, ("effects", MakeSource(actor.transform, "Player effects", 0, 1)),
                ("footsteps", MakeSource(actor.transform, "Player footsteps", 0, 1)),
                ("action", MakeSource(actor.transform, "Player action", 0, 1)),
                ("shot", Clip("Combat/Rifle/RifleShot.mp3")), ("dryFire", Clip("Combat/Rifle/RifleDryFire.wav")),
                ("reload", Clip("Combat/Rifle/RifleReload.wav")), ("walk", Clip("Player/Footsteps/Walk.mp3")),
                ("run", Clip("Player/Footsteps/Run.wav")), ("hurt", Clip("Player/Voice/PlayerHurt.wav")),
                ("punchSwing", Clip("Combat/Melee/PunchSwing.wav")), ("punchHit", Clip("Combat/Melee/PunchHit.wav")),
                ("medkit", Clip("Interactions/MedkitUse.wav")), ("repair", Clip("Interactions/ElectricalRepair.wav")));
            actor.transform.Find("Player footsteps").GetComponent<AudioSource>().loop = true;
        }

        private static void ConfigureEnemy(GameObject enemy, float pitch)
        {
            var source = EnsureComponent<AudioSource>(enemy);
            ConfigureSource(source, 1, 16);
            source.pitch = pitch;
            var sound = EnsureComponent<EnemySound>(enemy);
            Set(sound, ("vocal", Clip("Enemies/Infected/InfectedVocal.wav")), ("hurt", Clip("Enemies/Infected/InfectedHurt.mp3")),
                ("death", Clip("Enemies/Infected/InfectedDeath.wav")));
        }

        private static void Loop(Transform root, string name, string clip, float volume)
        {
            var source = MakeSource(root, name, 0, 1);
            source.clip = Clip(Ambience + clip);
            source.volume = volume;
            source.loop = source.playOnAwake = true;
        }

        private static AudioSource MakeSource(Transform parent, string name, float spatialBlend, float range)
        {
            var child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }
            var source = EnsureComponent<AudioSource>(child.gameObject);
            ConfigureSource(source, spatialBlend, range);
            return source;
        }

        private static void ConfigureSource(AudioSource source, float spatialBlend, float range)
        {
            source.playOnAwake = false;
            source.spatialBlend = spatialBlend;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1;
            source.maxDistance = range;
        }

        private static T EnsureComponent<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T component) ? component : target.AddComponent<T>();

        private static AudioClip Clip(string path) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/" + path)
                ?? throw new InvalidOperationException("Missing audio clip " + path);

        private static void Set(UnityEngine.Object target, params (string field, UnityEngine.Object value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach (var (field, value) in fields) serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigurePrefab(string path, Action<GameObject> configure)
        {
            ProjectBackups.PreserveAsset(path, Backup);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                configure(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
