#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using EchoesOfTheFog.Combat;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Enemy;
using EchoesOfTheFog.Interaction;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.Player;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EchoesOfTheFog.Tests
{
    public sealed class ForestOpeningTests : InputTestFixture
    {
        private Keyboard keyboard;
        private Mouse mouse;
        private PlayerEquipment equipment;
        private PlayerInputReader input;
        private Rigidbody body;
        private WeaponPickup pickup;
        private ForestMission mission;
        private int savedProgress;
        private string savedEntry;

        [SetUp]
        public void SaveCampaignPreferences() => ForestGameFlowTests.SaveCampaignPreferences(out savedProgress, out savedEntry);

        private IEnumerator OpenForest()
        {
            keyboard = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(GameScenes.Forest, new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(0.25f);
            equipment = Object.FindFirstObjectByType<PlayerEquipment>(); input = equipment.GetComponent<PlayerInputReader>(); body = equipment.GetComponent<Rigidbody>();
            pickup = Object.FindFirstObjectByType<WeaponPickup>(); mission = Object.FindFirstObjectByType<ForestMission>();
            input.SetCursorCaptured(true);
            Assert.That(equipment.HasWeapon, Is.False); Assert.That(equipment.WeaponVisual.activeInHierarchy, Is.False);
            Assert.That(mission.Objective, Is.EqualTo(ForestObjective.FindCrossing));
        }
        private void MoveToPickup()
        {
            Vector3 towardSpawn = Vector3.ProjectOnPlane(body.position - pickup.transform.position, Vector3.up).normalized;
            Vector3 position = pickup.transform.position + towardSpawn * 1.4f;
            PlaceOnFloor(position);
            equipment.GetComponent<PlayerCameraRig>().SetViewAngles(Quaternion.LookRotation(-towardSpawn).eulerAngles.y, 12);
        }
        private void PlaceOnFloor(Vector3 position)
        {
            int mask = ~((1 << LayerMask.NameToLayer("Player")) | (1 << LayerMask.NameToLayer("Enemy")) | (1 << LayerMask.NameToLayer("Interactable")));
            Assert.That(Physics.Raycast(position + Vector3.up * 6, Vector3.down, out var hit, 15, mask, QueryTriggerInteraction.Ignore), Is.True);
            body.position = hit.point + Vector3.up * 0.04f; body.linearVelocity = Vector3.zero; Physics.SyncTransforms();
        }
        private IEnumerator PressF()
        { Press(keyboard.fKey); yield return null; Release(keyboard.fKey); yield return null; }

        [UnityTest]
        public IEnumerator UnarmedHookDealsFifteenDamageAndEnemyHitPlaysBodyReaction()
        {
            yield return OpenForest();
            equipment.GetComponent<PlayerCameraRig>().SetViewAngles(0, 12);
            var animator = equipment.GetComponentInChildren<Animator>();
            var player = equipment.GetComponent<Health>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Enemies/Runner.prefab");
            var enemy = Object.Instantiate(prefab, body.position + Vector3.forward * 1.35f, Quaternion.identity);
            enemy.GetComponent<RunnerBrain>().enabled = false;
            enemy.GetComponent<NavMeshAgent>().enabled = false;
            var enemyHealth = enemy.GetComponent<Health>();
            float initial = enemyHealth.CurrentHealth;
            Physics.SyncTransforms();

            float pressedAt = Time.time;
            Press(mouse.leftButton);
            yield return null;
            Assert.That(enemyHealth.CurrentHealth, Is.EqualTo(initial));
            float deadline = Time.time + 2;
            while (enemyHealth.CurrentHealth == initial && Time.time < deadline) yield return null;
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Hook Punch"), Is.True);
            Assert.That(enemyHealth.CurrentHealth, Is.EqualTo(initial - 15));
            Assert.That(Time.time - pressedAt, Is.LessThan(.40f), "The hook needs a short windup.");
            yield return new WaitForSeconds(2.2f);
            Assert.That(enemyHealth.CurrentHealth, Is.EqualTo(initial - 15), "Holding the button must not repeat a punch.");
            Release(mouse.leftButton);
            yield return null;

            var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.transform.position = body.position + new Vector3(0, 1, .75f);
            cover.transform.localScale = new Vector3(1, 2, .1f);
            Physics.SyncTransforms();
            Press(mouse.leftButton);
            yield return new WaitForSeconds(.2f);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Hook Punch"), Is.True);
            while (animator.GetCurrentAnimatorStateInfo(0).IsName("Hook Punch")) yield return null;
            Release(mouse.leftButton);
            Assert.That(enemyHealth.CurrentHealth, Is.EqualTo(initial - 15), "Punches must respect cover.");
            Object.Destroy(cover);
            Object.Destroy(enemy);

            player.TakeEnemyDamage(10);
            yield return new WaitForSeconds(.15f);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Hit To Body"), Is.True);
            Assert.That(equipment.TryEquipWeapon(), Is.True);
            yield return new WaitForSeconds(.2f);
            player.TakeEnemyDamage(10);
            yield return new WaitForSeconds(.15f);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Hit To Body"), Is.False);

            equipment.ToggleWeapon();
            yield return null;
            Press(mouse.leftButton);
            yield return new WaitForSeconds(.2f);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Hook Punch"), Is.True);
            Release(mouse.leftButton);
        }

        [UnityTest]
        public IEnumerator PlayerCanWalkAcrossBothBridgeEntrancesWithoutJumping()
        {
            yield return CrossBridge(false);
        }

        [UnityTest]
        public IEnumerator PlayerCanSprintAcrossBothBridgeEntrancesWithoutLeavingGround()
        {
            yield return CrossBridge(true);
        }

        private IEnumerator CrossBridge(bool sprint)
        {
            yield return OpenForest();
            var deck = GameObject.Find("Timber deck collider").GetComponent<BoxCollider>();
            var bounds = new Bounds(deck.transform.TransformPoint(deck.center), Vector3.Scale(deck.size, deck.transform.lossyScale));
            var motor = equipment.GetComponent<PlayerMotor>();
            var camera = equipment.GetComponent<PlayerCameraRig>();
            var start = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - 2.5f);
            var end = new Vector3(bounds.center.x, bounds.center.y, bounds.max.z + 2.5f);
            PlaceOnFloor(start);

            foreach (float direction in new[] { 1f, -1f })
            {
                camera.SetViewAngles(direction > 0 ? 0 : 180, 12);
                yield return new WaitForFixedUpdate();
                InputSystem.QueueStateEvent(keyboard, sprint ? new KeyboardState(Key.W, Key.LeftShift) : new KeyboardState(Key.W));
                float destination = direction > 0 ? end.z : start.z;
                float deadline = Time.time + 6f;
                float highest = body.position.y;
                float lowest = highest;
                bool reachedRunSpeed = false;
                bool leftGroundAtSeam = false;
                float peakRiseSpeed = 0;
                while ((destination - body.position.z) * direction > 0 && Time.time < deadline)
                {
                    yield return new WaitForFixedUpdate();
                    highest = Mathf.Max(highest, body.position.y);
                    lowest = Mathf.Min(lowest, body.position.y);
                    reachedRunSpeed |= motor.IsSprinting && Mathf.Abs(body.linearVelocity.z) >= motor.RunSpeed * .9f;
                    if (Mathf.Abs(body.position.z - bounds.min.z) < .65f || Mathf.Abs(body.position.z - bounds.max.z) < .65f)
                    {
                        leftGroundAtSeam |= !motor.IsGrounded;
                        peakRiseSpeed = Mathf.Max(peakRiseSpeed, body.linearVelocity.y);
                    }
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Assert.That((destination - body.position.z) * direction, Is.LessThanOrEqualTo(0));
                Assert.That(highest - lowest, Is.LessThan(.18f), "Feet should stay close to the deck and approach.");
                Assert.That(motor.IsGrounded, Is.True);
                if (sprint)
                {
                    Assert.That(reachedRunSpeed, Is.True);
                    Assert.That(peakRiseSpeed, Is.LessThan(.45f), $"Unexpected lift near the bridge in direction {direction}.");
                    Assert.That(leftGroundAtSeam, Is.False);
                }
            }
        }

        [UnityTest]
        public IEnumerator UnarmedStartBlocksAimAndReloadAndUsesUnarmedIdle()
        {
            yield return OpenForest();
            var rifle = equipment.GetComponent<HitscanRifle>();
            Assert.That(rifle.Loaded, Is.Zero); Assert.That(rifle.Reserve, Is.Zero); Assert.That(rifle.TryFire(), Is.False); Assert.That(rifle.TryStartReload(), Is.False);
            Press(mouse.rightButton); yield return new WaitForSeconds(0.2f);
            Assert.That(equipment.GetComponent<PlayerCameraRig>().IsAiming, Is.False); Release(mouse.rightButton);
            Press(keyboard.rKey); yield return new WaitForSeconds(0.25f);
            Assert.That(rifle.IsInFirePose, Is.False); Assert.That(rifle.IsReloading, Is.False); Assert.That(rifle.Loaded, Is.Zero);
            var animator = equipment.GetComponentInChildren<Animator>();
            Assert.That(animator.GetCurrentAnimatorClipInfo(0).Any(info => info.clip.name == "Idle" && info.weight > 0.9f), Is.True);
            Assert.That(animator.GetLayerWeight(1), Is.EqualTo(0).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator UnarmedJumpKeepsItsLandingPoseThroughTheBlend()
        {
            yield return OpenForest();
            var motor = equipment.GetComponent<PlayerMotor>();
            var animator = equipment.GetComponentInChildren<Animator>();
            Press(keyboard.spaceKey); yield return null; Release(keyboard.spaceKey);
            float deadline = Time.time + 1.7f;
            bool sawJump = false, landed = false;
            float startY = body.position.y, peakY = startY, lastPhase = 0;
            while (Time.time < deadline)
            {
                yield return null;
                peakY = Mathf.Max(peakY, body.position.y);
                if (!motor.IsGrounded)
                {
                    lastPhase = animator.GetFloat("JumpPhase");
                    sawJump |= animator.GetCurrentAnimatorClipInfo(0).Any(info => info.clip.name == "Jump_new2" && info.weight > .9f);
                }
                else if (sawJump)
                {
                    Assert.That(lastPhase, Is.GreaterThan(.65f));
                    Assert.That(animator.GetFloat("JumpPhase"), Is.EqualTo(lastPhase).Within(.04f));
                    landed = true;
                    break;
                }
            }
            Assert.That(landed, Is.True);
            Assert.That(equipment.HasWeapon, Is.False);
            Assert.That(peakY - startY, Is.InRange(1f, 1.4f));
        }

        [UnityTest]
        public IEnumerator FirstRunnerAppearsBeforeTheGroundWeaponIsCollected()
        {
            yield return OpenForest();
            var hunt = mission.SporeHunt;
            var point = hunt.NextEncounter.Value;
            Assert.That(pickup.transform.position.z, Is.GreaterThan(point.z + 10f));
            Assert.That(Physics.Raycast(pickup.transform.position + Vector3.up, Vector3.down, out var ground, 2f,
                ~0, QueryTriggerInteraction.Ignore), Is.True);
            float modelBottom = pickup.GetComponentsInChildren<MeshRenderer>().Min(renderer => renderer.bounds.min.y);
            Assert.That(modelBottom - ground.point.y, Is.InRange(-.03f, .06f));

            PlaceOnFloor(point);
            float deadline = Time.time + 2f;
            while (!hunt.GetComponentInChildren<RunnerBrain>() && Time.time < deadline) yield return null;
            var runner = hunt.GetComponentInChildren<RunnerBrain>();
            Assert.That(runner, Is.Not.Null);
            Assert.That(equipment.HasWeapon, Is.False);
            var enemyHealth = runner.GetComponent<Health>();
            enemyHealth.TakeDamage(enemyHealth.MaxHealth);
            yield return new WaitForSeconds(1.8f);
            Assert.That(hunt.Killed, Is.EqualTo(1));
            Assert.That(hunt.GetComponentsInChildren<RunnerBrain>().Count(enemy => !enemy.GetComponent<Health>().IsDead), Is.Zero);

            MoveToPickup();
            yield return new WaitForSeconds(.15f);
            yield return PressF();
            Assert.That(equipment.HasWeapon, Is.True);
            Assert.That(hunt.NextEncounter.Value.z, Is.GreaterThanOrEqualTo(pickup.transform.position.z));
            // Simulate crossing before the spawn has time to fire near the lantern.
            PlaceOnFloor(new Vector3(pickup.transform.position.x, 0, 20f));
            deadline = Time.time + 4f;
            while (hunt.NextEncounter.Value.z < 20f && Time.time < deadline) yield return null;
            Assert.That(hunt.NextEncounter.Value.z, Is.GreaterThanOrEqualTo(20f));
        }

        [UnityTest]
        public IEnumerator FPickupChecksRangeCoverAndDoesNotFireUntilMouseIsReleased()
        {
            yield return OpenForest();
            yield return PressF(); Assert.That(equipment.HasWeapon, Is.False, "A distant pickup must not be collected.");
            MoveToPickup(); yield return new WaitForSeconds(0.2f);
            var interactor = equipment.GetComponent<PlayerInteractor>();
            Vector3 eye = equipment.transform.position + Vector3.up, target = pickup.GetComponent<Collider>().bounds.center;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Interaction occlusion test";
            wall.transform.SetPositionAndRotation((eye + target) * 0.5f, Quaternion.LookRotation(target - eye)); wall.transform.localScale = new Vector3(2, 2, 0.08f); Physics.SyncTransforms();
            yield return PressF(); Assert.That(equipment.HasWeapon, Is.False, "Interaction must not pass through cover.");
            Object.Destroy(wall); yield return null; Physics.SyncTransforms(); yield return new WaitForSeconds(0.15f);
            Assert.That(interactor.CurrentPrompt, Does.Contain("F"));
            yield return Capture("Weapon_prompt");
            int equippedEvents = 0; equipment.WeaponEquipped += () => equippedEvents++;
            Press(mouse.leftButton); yield return null;
            yield return PressF();
            Assert.That(equipment.HasWeapon, Is.True); Assert.That(equipment.WeaponVisual.activeInHierarchy, Is.True); Assert.That(pickup.gameObject.activeSelf, Is.False);
            Assert.That(mission.Objective, Is.EqualTo(ForestObjective.FindCrossing));
            var rifle = equipment.GetComponent<HitscanRifle>(); yield return new WaitForSeconds(0.25f);
            Assert.That(rifle.Loaded, Is.EqualTo(30), "Holding fire before picking up must not accidentally discharge the new weapon.");
            Release(mouse.leftButton); yield return null; yield return PressF(); Assert.That(equippedEvents, Is.EqualTo(1));
            Assert.That(equipment.GetComponentInChildren<Animator>().GetFloat("Armed"), Is.EqualTo(1));
            yield return Capture("Weapon_equipped");
            Press(mouse.leftButton); yield return null; Release(mouse.leftButton); yield return null;
            Assert.That(rifle.Loaded, Is.EqualTo(29), "Firing should unlock after weapon pickup and a fresh mouse press.");
        }

        [UnityTest]
        public IEnumerator GateRequiresSporeHuntThenCompletesAndReturnsToMenu()
        {
            yield return OpenForest();
            var gate = Object.FindFirstObjectByType<ForestExitTrigger>();
            PlaceOnFloor(mission.CurrentTarget.position); yield return new WaitForSeconds(0.1f);
            Assert.That(mission.Objective, Is.EqualTo(ForestObjective.ReachVillage));
            Assert.That(equipment.HasWeapon, Is.False);
            Assert.That(mission.ReachVillage(equipment), Is.False);
            yield return FinishSporeHunt(mission);
            int completions = 0; mission.ObjectiveChanged += objective => { if (objective == ForestObjective.Completed) completions++; };
            PlaceOnFloor(gate.transform.position);
            float timeout = Time.realtimeSinceStartup + 2;
            while (mission.Objective != ForestObjective.Completed && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.That(mission.Objective, Is.EqualTo(ForestObjective.Completed)); Assert.That(completions, Is.EqualTo(1));
            Assert.That(input.CanControl, Is.False); Assert.That(Time.timeScale, Is.Zero);
            Assert.That(mission.ReachVillage(equipment), Is.False);
            yield return Capture("Forest_completed");
            var menuButton = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(button => button.name == "ForestMenuButton");
            var rect = menuButton.GetComponent<RectTransform>(); Set(mouse.position, RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)));
            yield return null; Press(mouse.leftButton); yield return null; Release(mouse.leftButton); yield return null;
            timeout = Time.realtimeSinceStartup + 8;
            while (SceneManager.GetActiveScene().path != GameScenes.MainMenu && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameScenes.MainMenu)); Assert.That(Time.timeScale, Is.EqualTo(1));
        }

        internal static IEnumerator FinishSporeHunt(ForestMission mission)
        {
            var player = mission.Player;
            var hunt = mission.SporeHunt;
            Assert.That(hunt, Is.Not.Null);
            player.GetComponent<PlayerInputReader>().SetCursorCaptured(true);
            if (!player.HasWeapon) Assert.That(player.TryEquipWeapon(), Is.True);
            int drops = 0;
            var body = player.GetComponent<Rigidbody>();
            Vector3 originalPosition = body.position;
            Vector3? stage = null;
            float deadline = Time.realtimeSinceStartup + 35;
            while (hunt.Killed < ForestSporeHunt.RunnerCount && Time.realtimeSinceStartup < deadline)
            {
                if (hunt.NextEncounter is Vector3 next && stage != next)
                {
                    stage = next;
                    body.position = next;
                    player.transform.position = next;
                    Physics.SyncTransforms();
                }
                foreach (var runner in hunt.GetComponentsInChildren<RunnerBrain>())
                {
                    var health = runner.GetComponent<Health>();
                    if (health.IsDead || !runner.NavigationReady) continue;
                    Assert.That(runner.Target, Is.EqualTo(player.GetComponent<Health>()));
                    health.TakeDamage(health.MaxHealth);
                    var sample = hunt.DroppedSample;
                    if (sample == null) continue;
                    drops++;
                    Assert.That(sample.GetComponentInChildren<Renderer>().sharedMaterial.shader.isSupported, Is.True);
                    Vector3 previous = body.position;
                    Vector3 atSample = sample.transform.position + Vector3.up * .04f;
                    body.position = atSample;
                    player.transform.position = atSample;
                    Physics.SyncTransforms();
                    yield return null;
                    Assert.That(sample.CanInteract(player.gameObject), Is.True);
                    Assert.That(player.GetComponent<PlayerInteractor>().TryInteract(), Is.True);
                    body.position = previous;
                    player.transform.position = previous;
                    Physics.SyncTransforms();
                    Assert.That(sample.gameObject.activeSelf, Is.False);
                }
                yield return null;
            }
            Assert.That(hunt.Killed, Is.EqualTo(10));
            Assert.That(drops, Is.EqualTo(1));
            Assert.That(hunt.CanFinish, Is.True);
            body.position = originalPosition;
            player.transform.position = originalPosition;
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator ReloadingForestRestoresPickupAndUnarmedObjective()
        {
            yield return OpenForest(); MoveToPickup(); yield return new WaitForSeconds(0.2f); yield return PressF();
            Assert.That(equipment.HasWeapon, Is.True);
            yield return SceneManager.LoadSceneAsync(GameScenes.Forest); yield return new WaitForSeconds(0.25f);
            Assert.That(Object.FindFirstObjectByType<PlayerEquipment>().HasWeapon, Is.False);
            Assert.That(Object.FindFirstObjectByType<WeaponPickup>(), Is.Not.Null);
            Assert.That(Object.FindFirstObjectByType<ForestMission>().Objective, Is.EqualTo(ForestObjective.FindCrossing));
        }

        [UnityTest]
        public IEnumerator DeadPlayerCannotPickUpOrCompleteObjective()
        {
            yield return OpenForest(); MoveToPickup(); yield return new WaitForSeconds(0.1f);
            equipment.GetComponent<Health>().TakeDamage(100); yield return PressF();
            Assert.That(equipment.HasWeapon, Is.False); Assert.That(pickup.CanInteract(equipment.gameObject), Is.False);
            Assert.That(equipment.TryEquipWeapon(), Is.False); Assert.That(mission.Objective, Is.EqualTo(ForestObjective.FindCrossing));
            Assert.That(mission.ReachVillage(equipment), Is.False);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            ForestGameFlowTests.RestoreCampaignPreferences(savedProgress, savedEntry);
            Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            var current = SceneManager.GetActiveScene();
            if (current.path == GameScenes.Forest || current.path == GameScenes.MainMenu)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("AfterForestOpeningTest")); yield return SceneManager.UnloadSceneAsync(current);
            }
            Time.timeScale = 1;
        }

        private static IEnumerator Capture(string name)
        {
            var camera = Camera.main; var canvas = Object.FindFirstObjectByType<Canvas>(); var scaler = canvas.GetComponent<CanvasScaler>();
            var previousMode = canvas.renderMode; var previousCamera = canvas.worldCamera; float plane = canvas.planeDistance, scale = canvas.scaleFactor;
            bool enabled = scaler.enabled; var previousTarget = camera.targetTexture; var active = RenderTexture.active;
            var target = new RenderTexture(1280, 720, 24); target.Create(); var pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target; scaler.enabled = false; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera;
                // Match overlay depth when capturing a live level: world geometry must not hide the UI.
                canvas.planeDistance = camera.nearClipPlane + 0.001f; canvas.scaleFactor = 2f / 3;
                Canvas.ForceUpdateCanvases(); yield return null; yield return null; Canvas.ForceUpdateCanvases();
                foreach (var text in canvas.GetComponentsInChildren<TMP_Text>()) { text.ForceMeshUpdate(); Assert.That(text.isTextOverflowing, Is.False, text.name + ": " + text.text); }
                camera.Render(); RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); pixels.Apply();
                Directory.CreateDirectory("Logs/OpeningFlow"); File.WriteAllBytes("Logs/OpeningFlow/" + name + ".png", pixels.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = previousMode; canvas.worldCamera = previousCamera; canvas.planeDistance = plane; canvas.scaleFactor = scale; scaler.enabled = enabled;
                camera.targetTexture = previousTarget; RenderTexture.active = active; target.Release(); Object.Destroy(target); Object.Destroy(pixels); Canvas.ForceUpdateCanvases();
            }
            yield return null;
        }
    }
}
#endif
