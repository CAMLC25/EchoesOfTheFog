#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Combat;
using EchoesOfTheFog.Enemy;
using EchoesOfTheFog.Interaction;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.Player;
using EchoesOfTheFog.UI;
using NUnit.Framework;
using TMPro;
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
    public sealed class VillageMapTests : InputTestFixture
    {
        private Keyboard keyboard;
        private int originalProgress;
        private string originalEntry;
        [SetUp]
        public void PreserveCampaignProgress()
        {
            ForestGameFlowTests.SaveCampaignPreferences(out originalProgress, out originalEntry);
        }
        private VillageRoute route;
        private PlayerInputReader input;
        private IEnumerator Open()
        {
            keyboard = InputSystem.AddDevice<Keyboard>(); InputSystem.AddDevice<Mouse>();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(GameScenes.Village, new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(.6f);
            route = Object.FindFirstObjectByType<VillageRoute>(); input = route.player; input.SetCursorCaptured(true);
        }
        private void Isolate()
        { foreach (var runner in Object.FindObjectsByType<RunnerBrain>(FindObjectsSortMode.None)) runner.gameObject.SetActive(false); }

        [UnityTest]
        public IEnumerator SurvivorsCanBeRescuedOnceAndFollowWithTheTruckKey()
        {
            yield return Open();
            Isolate();
            var survivors = Object.FindObjectsByType<VillageSurvivor>(FindObjectsSortMode.None);
            Assert.That(survivors.Length, Is.EqualTo(3));
            var clinicTable = GameObject.Find("Clinic interior supply table");
            Assert.That(clinicTable, Is.Not.Null);
            var supplies = Object.FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None);
            Assert.That(supplies.Count(item => item.Kind == SupplyKind.Ammo), Is.EqualTo(2));
            Assert.That(supplies.Count(item => item.Kind == SupplyKind.Medkit), Is.EqualTo(2));
            Assert.That(supplies.All(item => item.transform.position.z > 99 &&
                Vector3.Distance(item.transform.position, clinicTable.transform.position) < 2f), Is.True);
            Assert.That(survivors.All(item => item.transform.position.z > 96), Is.True);
            Assert.That(survivors.All(item => !item.CanInteract(input.gameObject)), Is.True);
            foreach (var survivor in survivors)
            {
                Assert.That(FootHeight(survivor), Is.InRange(0f, .16f), survivor.name);
            }
            Assert.That(route.ActivatePower(), Is.True);
            yield return new WaitForSeconds(2.8f);
            var body = input.GetComponent<Rigidbody>();
            foreach (var survivor in survivors)
            {
                var avatar = survivor.GetComponentInChildren<Animator>().avatar;
                Assert.That(avatar.isValid && avatar.isHuman, Is.True);
                body.position = survivor.transform.position + new Vector3(0, .04f, -.6f);
                body.linearVelocity = Vector3.zero;
                Physics.SyncTransforms();
                yield return new WaitForSeconds(.18f);
                Press(keyboard.fKey);
                yield return null;
                Release(keyboard.fKey);
                yield return null;
                Assert.That(survivor.IsRescued, Is.True, survivor.name);
                Assert.That(survivor.CanInteract(input.gameObject), Is.False);
            }
            Assert.That(route.RescuedCount, Is.EqualTo(3));
            Assert.That(route.HasTruckKey, Is.True);
            yield return null;
            yield return null;
            var patrol = GameObject.Find("Clinic road patrol");
            Assert.That(patrol, Is.Not.Null);
            var roadRunners = patrol.GetComponentsInChildren<RunnerBrain>();
            Assert.That(roadRunners.Length, Is.EqualTo(2));
            Assert.That(roadRunners.All(runner => runner.NavigationReady && runner.Target == input.GetComponent<Health>()), Is.True);
            foreach (var runner in roadRunners) runner.gameObject.SetActive(false);
            body.position = new Vector3(0, .04f, 81);
            body.linearVelocity = Vector3.zero;
            Physics.SyncTransforms();
            float deadline = Time.time + 12;
            while (Time.time < deadline && survivors.Any(s => !s.IsFollowing || s.transform.position.z > 87))
                yield return null;
            Assert.That(survivors.All(s => s.IsFollowing && s.transform.position.z <= 87), Is.True);

            input.GetComponent<PlayerCameraRig>().SetViewAngles(180, 9);
            var models = survivors.Select(s => s.GetComponentInChildren<Animator>().transform).ToArray();
            var modelOffsets = models.Select(model => Vector3.ProjectOnPlane(model.localPosition, Vector3.up)).ToArray();
            Press(keyboard.wKey);
            deadline = Time.time + 4;
            while (Time.time < deadline && body.position.z > 75)
            {
                var before = survivors.Select(s => s.transform.position).ToArray();
                yield return null;
                for (int i = 0; i < survivors.Length; i++)
                {
                    float step = Vector3.ProjectOnPlane(survivors[i].transform.position - before[i], Vector3.up).magnitude;
                    Assert.That(step, Is.LessThan(5f * Time.deltaTime + .15f), survivors[i].name);
                    var modelOffset = Vector3.ProjectOnPlane(models[i].localPosition, Vector3.up);
                    Assert.That(Vector3.Distance(modelOffset, modelOffsets[i]), Is.LessThan(.001f), survivors[i].name);
                    Assert.That(FootHeight(survivors[i]), Is.InRange(-.06f, .16f), survivors[i].name);
                }
            }
            Release(keyboard.wKey);
            Assert.That(body.position.z, Is.LessThanOrEqualTo(75f));
            deadline = Time.time + 6;
            while (Time.time < deadline && survivors.Any(s => s.transform.position.z > 80))
                yield return null;
            Assert.That(survivors.All(s => s.transform.position.z <= 80), Is.True);

            var departure = Object.FindFirstObjectByType<VillageDeparture>();
            Assert.That(departure.AmbushStarted, Is.True);
            var attackers = Object.FindObjectsByType<RunnerBrain>(FindObjectsSortMode.None).Where(runner => runner.name == "Escort Runner").ToArray();
            Assert.That(attackers.Any(runner => runner.NavigationReady && runner.Target.GetComponent<VillageSurvivor>() != null), Is.True);
            Assert.That(Object.FindObjectsByType<RunnerBrain>(FindObjectsSortMode.None).Any(runner => runner.name == "Escort Tanker" && runner.NavigationReady), Is.True);
            foreach (var runner in Object.FindObjectsByType<RunnerBrain>(FindObjectsSortMode.None)) runner.gameObject.SetActive(false);
            body.position = departure.transform.position + Vector3.left;
            body.linearVelocity = Vector3.zero; Physics.SyncTransforms();
            input.GetComponent<PlayerCameraRig>().SetViewAngles(90, 9);
            deadline = Time.time + 20;
            while (!departure.PartyAtVehicle && Time.time < deadline)
            {
                foreach (var runner in Object.FindObjectsByType<RunnerBrain>(FindObjectsSortMode.None)) runner.gameObject.SetActive(false);
                yield return null;
            }
            Assert.That(departure.PartyAtVehicle, Is.True);
            yield return Capture("GameView_ScoutCar");
            Press(keyboard.fKey); yield return null; Release(keyboard.fKey); yield return null;
            Assert.That(input.IsDriving, Is.True);
            var engine = departure.vehicle.Find("Engine audio").GetComponent<AudioSource>();
            Assert.That(engine.isPlaying && engine.loop, Is.True);
            float idlePitch = engine.pitch;
            Assert.That(route.interactionLabel.text, Is.EqualTo("QUAN SÁT: Chuột · DI CHUYỂN: W/S · ĐIỀU HƯỚNG: A/D"));
            Assert.That(departure.victoryPanel.activeSelf, Is.False);
            var suppliesHud = Object.FindFirstObjectByType<PlayerSuppliesHUD>();
            Assert.That(suppliesHud.inventoryPanel.activeSelf, Is.False);
            Assert.That(suppliesHud.transform.Find("Player vitals").gameObject.activeSelf, Is.False);
            yield return Capture("GameView_Driving");
            var cameraRig = input.GetComponent<PlayerCameraRig>();
            float heading = departure.vehicle.eulerAngles.y;
            cameraRig.SetViewAngles(heading + 65f, 15);
            Press(keyboard.wKey);
            yield return new WaitForSeconds(.3f);
            Release(keyboard.wKey);
            Assert.That(engine.pitch, Is.GreaterThan(idlePitch));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(heading, departure.vehicle.eulerAngles.y)), Is.LessThan(.1f));
            deadline = Time.time + 16;
            while (!departure.victoryPanel.activeSelf && Time.time < deadline)
            {
                var position = departure.vehicle.position;
                Vector3 direction = new Vector3(-position.x, 0, -7f);
                float turn = Vector3.SignedAngle(departure.vehicle.forward, direction, Vector3.up);
                var keys = turn < -5 ? new KeyboardState(Key.W, Key.A) : turn > 5 ? new KeyboardState(Key.W, Key.D) : new KeyboardState(Key.W);
                InputSystem.QueueStateEvent(keyboard, keys);
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Assert.That(departure.vehicle.position.z, Is.LessThanOrEqualTo(departure.exit.position.z), $"Vehicle stopped at {departure.vehicle.position}");
            Assert.That(Object.FindFirstObjectByType<ForestGameFlow>().State, Is.EqualTo(ForestPlayState.Completed));
            Assert.That(CampaignProgress.CompletedLevels, Is.GreaterThanOrEqualTo(2));
            Assert.That(departure.victoryPanel.activeSelf, Is.True);
            Assert.That(engine.isPlaying, Is.False);
            Assert.That(route.objectiveLabel.GetComponentInParent<Canvas>().enabled, Is.False);
            Assert.That(suppliesHud.GetComponent<Canvas>().enabled, Is.False);
            yield return Capture("GameView_Victory");
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameScenes.Village));
        }

        [UnityTest]
        public IEnumerator TankerUsesItsOwnHealthAndHumanoidAnimation()
        {
            yield return Open();
            var departure = Object.FindFirstObjectByType<VillageDeparture>();
            var tanker = Object.Instantiate(departure.tankerPrefab, new Vector3(8, 0, 64), Quaternion.identity);
            yield return null;
            Assert.That(tanker.NavigationReady, Is.True);
            var health = tanker.GetComponent<Health>();
            var rifle = UnityEditor.AssetDatabase.LoadAssetAtPath<RifleConfig>("Assets/Game/Data/Weapons/PrototypeRifle.asset");
            Assert.That(health.MaxHealth, Is.EqualTo(rifle.damage * 4));
            for (int shot = 0; shot < 3; shot++) health.TakeDamage(rifle.damage);
            Assert.That(health.IsDead, Is.False);
            health.TakeDamage(rifle.damage);
            Assert.That(health.IsDead, Is.True);
            var animator = tanker.GetComponentInChildren<Animator>();
            Assert.That(animator.isHuman, Is.True);
            Assert.That(animator.runtimeAnimatorController.animationClips.Any(clip => clip.name == "Tanker Zombie Walk"), Is.True);
            Assert.That(tanker.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(renderer => renderer.sharedMaterials)
                .All(material => material != null && material.shader.isSupported && material.mainTexture != null), Is.True);
            Object.Destroy(tanker.gameObject);
        }

        private static float FootHeight(Component actor)
        {
            var animator = actor.GetComponentInChildren<Animator>();
            var leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            int actorLayers = LayerMask.GetMask("Player", "Enemy", "Interactable");
            Assert.That(Physics.Raycast(actor.transform.position + Vector3.up * .4f, Vector3.down,
                out var floor, .95f, ~actorLayers, QueryTriggerInteraction.Ignore), Is.True, actor.name);
            return Mathf.Min(leftFoot.position.y, rightFoot.position.y) - floor.point.y;
        }
        [UnityTest]
        public IEnumerator VillageStartsArmedWithFourRunnersAndOneTanker()
        {
            yield return Open(); Assert.That(input.GetComponent<PlayerEquipment>().HasWeapon, Is.True); Assert.That(input.GetComponent<Health>().CurrentHealth, Is.EqualTo(100));
            Assert.That(route.PowerOn, Is.False); Assert.That(route.GateOpen, Is.False); Assert.That(route.bridgeFloor.enabled, Is.True);
            var runners = Object.FindObjectsByType<RunnerBrain>(FindObjectsSortMode.None); Assert.That(runners.Length, Is.EqualTo(5));
            Assert.That(runners.Count(enemy => enemy.name == "Generator Tanker"), Is.EqualTo(1));
            int safeArea = NavMesh.GetAreaFromName("Clinic Safe Bank");
            Assert.That(safeArea, Is.GreaterThanOrEqualTo(0));
            foreach (var runner in runners)
            {
                Assert.That(runner.NavigationReady, Is.True);
                Assert.That(runner.Target, Is.EqualTo(input.GetComponent<Health>()));
                Assert.That(runner.transform.position.z, Is.LessThan(36));
                Assert.That(runner.GetComponent<NavMeshAgent>().areaMask & (1 << safeArea), Is.Zero);
                Assert.That(FootHeight(runner), Is.InRange(-.06f, .16f), runner.name);
            }
            Assert.That(NavMesh.SamplePosition(new Vector3(0, 0, 30), out var from, 2, NavMesh.AllAreas), Is.True);
            Assert.That(NavMesh.SamplePosition(new Vector3(0, 0, 50), out var to, 2, NavMesh.AllAreas), Is.True);
            var path = new NavMeshPath(); NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path);
            Assert.That(path.status, Is.Not.EqualTo(NavMeshPathStatus.PathComplete), "Closed gate must prevent crossing.");
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                foreach (var material in renderer.sharedMaterials) Assert.That(material != null && material.shader != null && material.shader.isSupported, Is.True, renderer.name);
            int groundedTrees = 0;
            foreach (var tree in Object.FindObjectsByType<Tree>(FindObjectsSortMode.None))
            {
                var position = tree.transform.position;
                if (Mathf.Abs(position.x) < 29 || Mathf.Abs(position.z - 40) > 28) continue;
                var ray = new Ray(new Vector3(position.x, 8, position.z), Vector3.down);
                if (!route.bridgeFloor.Raycast(ray, out var ground, 12)) continue;
                var renderer = tree.GetComponentInChildren<MeshRenderer>();
                Assert.That(renderer.bounds.min.y, Is.EqualTo(ground.point.y - .035f).Within(.04f), tree.name);
                groundedTrees++;
            }
            Assert.That(groundedTrees, Is.GreaterThan(0));
            Assert.That(Physics.Raycast(new Vector3(-12, .25f, -13), Vector3.forward, 5), Is.True);
            Assert.That(Physics.Raycast(new Vector3(12, .25f, -13), Vector3.forward, 5), Is.True);
            var streetPath = new NavMeshPath();
            Assert.That(NavMesh.CalculatePath(new Vector3(0, 0, -15), new Vector3(0, 0, 2), NavMesh.AllAreas, streetPath), Is.True);
            Assert.That(streetPath.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
            yield return Capture("GameView_Start");
            var body = input.GetComponent<Rigidbody>();
            body.position = new Vector3(-2, .04f, -1);
            body.linearVelocity = Vector3.zero;
            input.GetComponent<PlayerCameraRig>().SetViewAngles(313, 12);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.4f);
            yield return Capture("GameView_ResidentialFrontage");
        }
        [UnityTest]
        public IEnumerator FPowerSwitchOpensGateAndPlayerCanCrossTheFixedBridge()
        {
            yield return Open(); Isolate(); var body = input.GetComponent<Rigidbody>();
            var cabinet = route.generatorTarget.parent.Find("Transformer cabinet");
            Assert.That(cabinet, Is.Not.Null);
            Assert.That(cabinet.GetComponent<Renderer>().sharedMaterial.shader.isSupported, Is.True);
            Assert.That(route.restoredLights.Length, Is.GreaterThan(2));
            Assert.That(route.restoredLights.All(light => !light.enabled), Is.True);
            body.position = route.generatorTarget.position + new Vector3(0, -1.1f, -1.2f); body.linearVelocity = Vector3.zero; Physics.SyncTransforms();
            yield return new WaitForSeconds(.15f);
            Press(keyboard.fKey); yield return new WaitForSeconds(.35f);
            var animator = input.GetComponentInChildren<Animator>();
            var equipment = input.GetComponent<PlayerEquipment>();
            Assert.That(input.IsRepairing, Is.True);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Fixing"), Is.True);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).speed, Is.EqualTo(1.5f));
            var repairClip = animator.GetCurrentAnimatorClipInfo(0).Single().clip;
            Assert.That(repairClip.name, Is.EqualTo("Repair"));
            float duration = repairClip.length / 1.5f;
            yield return Capture("GameView_TransformerRepair");
            Assert.That(equipment.WeaponVisual.activeSelf, Is.False);
            Release(keyboard.fKey); yield return null;
            Assert.That(input.IsRepairing, Is.True);
            yield return new WaitForSeconds(duration * .5f);
            Assert.That(route.PowerOn, Is.False, "The repair must wait for the end of Fixing.");
            Assert.That(route.restoredLights.All(light => !light.enabled), Is.True);
            float repairDeadline = Time.time + duration;
            while (!route.PowerOn && Time.time < repairDeadline) yield return null;
            Assert.That(route.PowerOn, Is.True); Assert.That(route.ActivatePower(), Is.False);
            Assert.That(route.restoredLights.All(light => light.enabled), Is.True);
            Assert.That(input.IsRepairing, Is.False);
            var flow = Object.FindFirstObjectByType<ForestGameFlow>(); flow.TogglePause(); float rotation = route.bridgePivot.localEulerAngles.x;
            yield return new WaitForSecondsRealtime(.2f); Assert.That(route.bridgePivot.localEulerAngles.x, Is.EqualTo(rotation).Within(.001f)); flow.Resume();
            yield return new WaitForSeconds(2.3f); Assert.That(route.GateOpen, Is.True); Assert.That(route.bridgeFloor.enabled, Is.True); Assert.That(route.bridgeBlocker.enabled, Is.False);
            yield return new WaitForSeconds(.3f);
            Assert.That(NavMesh.SamplePosition(new Vector3(0, 0, 30), out var from, 2, NavMesh.AllAreas), Is.True);
            Assert.That(NavMesh.SamplePosition(route.clinicTarget.position, out var to, 2, NavMesh.AllAreas), Is.True);
            var path = new NavMeshPath(); Assert.That(NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path), Is.True); Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
            NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas & ~(1 << NavMesh.GetAreaFromName("Clinic Safe Bank")), path);
            Assert.That(path.status, Is.Not.EqualTo(NavMeshPathStatus.PathComplete), "Runners must remain out after the gate opens.");
            var motor = input.GetComponent<PlayerMotor>();
            foreach (bool sprint in new[] { false, true })
            foreach (float direction in new[] { 1f, -1f })
            {
                float destination = direction > 0 ? 49 : 31;
                body.position = new Vector3(0, .04f, direction > 0 ? 31 : 49);
                body.linearVelocity = Vector3.zero;
                input.GetComponent<PlayerCameraRig>().SetViewAngles(direction > 0 ? 0 : 180, 12);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(.15f);
                InputSystem.QueueStateEvent(keyboard, sprint ? new KeyboardState(Key.W, Key.LeftShift) : new KeyboardState(Key.W));
                float deadline = Time.time + 10;
                float peakRise = 0;
                bool lostGround = false, reachedRunSpeed = false;
                while ((destination - body.position.z) * direction > 0 && Time.time < deadline)
                {
                    yield return new WaitForFixedUpdate();
                    reachedRunSpeed |= motor.IsSprinting && Mathf.Abs(body.linearVelocity.z) >= .9f * motor.RunSpeed;
                    if (body.position.z < 33 || body.position.z > 47) continue;
                    peakRise = Mathf.Max(peakRise, body.linearVelocity.y);
                    lostGround |= !motor.IsGrounded;
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Assert.That((destination - body.position.z) * direction, Is.LessThanOrEqualTo(0));
                Assert.That(peakRise, Is.LessThan(.45f), $"Unexpected lift on the bridge. Sprint={sprint}, direction={direction}.");
                Assert.That(lostGround, Is.False);
                if (sprint) Assert.That(reachedRunSpeed, Is.True);
                Assert.That(input.GetComponent<Health>().CurrentHealth, Is.EqualTo(100));
            }
            body.position = new Vector3(12, .04f, 31); body.linearVelocity = Vector3.zero;
            input.GetComponent<PlayerCameraRig>().SetViewAngles(330, 9);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.4f);
            yield return Capture("GameView_CanalBank");
            body.position = new Vector3(0, .04f, 90); body.linearVelocity = Vector3.zero; Physics.SyncTransforms();
            yield return new WaitForSeconds(.4f); Assert.That(route.AtClinic, Is.True);
            yield return Capture("GameView_Clinic");
        }

        [UnityTest]
        public IEnumerator NumberOneHolstersAndDrawsWithoutLosingAmmo()
        {
            yield return Open();
            Isolate();
            var equipment = input.GetComponent<PlayerEquipment>();
            var rifle = input.GetComponent<EchoesOfTheFog.Combat.HitscanRifle>();
            int loaded = rifle.Loaded;
            int reserve = rifle.Reserve;
            Press(keyboard.digit1Key); yield return null;
            Release(keyboard.digit1Key); yield return null;
            Assert.That(equipment.HasWeapon, Is.True);
            Assert.That(equipment.WeaponVisual.activeSelf, Is.False);
            Assert.That(rifle.TryFire(), Is.False);
            Assert.That(rifle.TryStartReload(), Is.False);
            Press(keyboard.digit1Key); yield return null;
            Release(keyboard.digit1Key); yield return null;
            Assert.That(rifle.IsEquipped, Is.True);
            Assert.That(rifle.Loaded, Is.EqualTo(loaded));
            Assert.That(rifle.Reserve, Is.EqualTo(reserve));
        }
        [UnityTest]
        public IEnumerator RescuedNpcFinishesDeathAnimationBeforeGameOver()
        {
            yield return Open();
            Isolate();
            Assert.That(route.ActivatePower(), Is.True);
            yield return new WaitForSeconds(2.2f);
            var survivor = Object.FindFirstObjectByType<VillageSurvivor>();
            var body = input.GetComponent<Rigidbody>();
            body.position = survivor.transform.position + new Vector3(0, .04f, -.6f);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.18f);
            Press(keyboard.fKey); yield return null; Release(keyboard.fKey);
            Assert.That(survivor.IsRescued, Is.True);
            var health = survivor.GetComponent<Health>();
            var animator = survivor.GetComponentInChildren<Animator>();
            var flow = Object.FindFirstObjectByType<ForestGameFlow>();
            health.TakeDamage(health.CurrentHealth);
            yield return null;
            Assert.That(flow.State, Is.EqualTo(ForestPlayState.Dying));
            Assert.That(flow.transform.Find("Game Over").gameObject.activeSelf, Is.False);
            float deadline = Time.realtimeSinceStartup + 8;
            while (flow.State == ForestPlayState.Dying && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(flow.State, Is.EqualTo(ForestPlayState.GameOver));
            var state = animator.GetCurrentAnimatorStateInfo(0);
            Assert.That(state.IsName("Death"), Is.True);
            Assert.That(state.normalizedTime, Is.GreaterThanOrEqualTo(1f));
        }

        [UnityTest]
        public IEnumerator CanalFallShowsGameOverAndRetryStaysInVillage()
        {
            yield return Open(); Isolate(); var body = input.GetComponent<Rigidbody>(); body.position = new Vector3(10, -1.4f, 40); body.linearVelocity = Vector3.zero; Physics.SyncTransforms();
            yield return new WaitForSecondsRealtime(.25f);
            var flow = Object.FindFirstObjectByType<ForestGameFlow>();
            float deadline = Time.realtimeSinceStartup + 8;
            while (flow.State == ForestPlayState.Dying && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(flow.State, Is.EqualTo(ForestPlayState.GameOver)); Assert.That(Time.timeScale, Is.Zero);
            flow.Restart(); yield return ForestGameFlowTests.WaitForLoadingScreen();
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameScenes.Village)); Assert.That(Object.FindFirstObjectByType<VillageRoute>().PowerOn, Is.False); Assert.That(Time.timeScale, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator ForestCompletionButtonLoadsPlayableVillage()
        {
            keyboard = InputSystem.AddDevice<Keyboard>(); InputSystem.AddDevice<Mouse>();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(GameScenes.Forest, new LoadSceneParameters(LoadSceneMode.Single)); yield return new WaitForSeconds(.2f);
            var equipment = Object.FindFirstObjectByType<PlayerEquipment>();
            Assert.That(equipment.HasWeapon, Is.False);
            var mission = Object.FindFirstObjectByType<ForestMission>();
            yield return ForestOpeningTests.FinishSporeHunt(mission);
            var rifle = equipment.GetComponent<HitscanRifle>();
            Assert.That(rifle.TryFire(), Is.True);
            rifle.AddReserveAmmo(17);
            equipment.GetComponent<PlayerSupplies>().AddMedkits(2);
            equipment.GetComponent<Health>().TakeDamage(25);
            equipment.ToggleWeapon();
            Assert.That(mission.ReachVillage(equipment), Is.True);
            string saveJson = File.ReadAllText(CampaignProgress.TestSavePath);
            Assert.That(saveJson, Does.Contain("\"version\": 1").And.Contain("\"completedLevels\": 1").And.Contain("\"villageEntry\""));
            yield return null;
            var button = GameObject.Find("ContinueVillageButton").GetComponent<Button>(); Assert.That(button, Is.Not.Null); button.onClick.Invoke();
            yield return ForestGameFlowTests.WaitForLoadingScreen();
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameScenes.Village)); Assert.That(Time.timeScale, Is.EqualTo(1));
            var village = Object.FindFirstObjectByType<VillageRoute>();
            Assert.That(village.player.CanControl, Is.True);
            var arch = GameObject.Find("Blackwood Village Environment").transform.Find("Struct_Fence1_Gate_A");
            Assert.That(Object.FindFirstObjectByType<VillageRoute>().player.transform.position.z, Is.GreaterThan(arch.position.z + 2));
            AssertVillageEntry(village);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(GameScenes.MainMenu, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Object.FindFirstObjectByType<MainMenuController>().ResumeCheckpoint();
            yield return ForestGameFlowTests.WaitForLoadingScreen();
            AssertVillageEntry(Object.FindFirstObjectByType<VillageRoute>());
        }

        private static void AssertVillageEntry(VillageRoute village)
        {
            var rifle = village.player.GetComponent<HitscanRifle>();
            Assert.That(rifle.Loaded, Is.EqualTo(29));
            Assert.That(rifle.Reserve, Is.EqualTo(107));
            Assert.That(village.player.GetComponent<PlayerSupplies>().Medkits, Is.EqualTo(2));
            Assert.That(village.player.GetComponent<Health>().CurrentHealth, Is.EqualTo(75));
            Assert.That(village.player.GetComponent<PlayerEquipment>().WeaponDrawn, Is.False);
            Assert.That(village.HasSporeSample, Is.True);
            var hud = Object.FindFirstObjectByType<PlayerSuppliesHUD>();
            Assert.That(hud.inventoryLabel.text, Does.Contain("Hộp cứu thương"));
            Assert.That(hud.inventoryPanel.transform.Find("Spore status").GetComponent<TMP_Text>().text, Is.EqualTo("Mẫu bào tử · Đã thu"));
        }
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            ForestGameFlowTests.RestoreCampaignPreferences(originalProgress, originalEntry);
            Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            var scene = SceneManager.GetActiveScene(); SceneManager.SetActiveScene(SceneManager.CreateScene("AfterVillageTest")); yield return SceneManager.UnloadSceneAsync(scene); Time.timeScale = 1;
        }
        private static IEnumerator Capture(string name)
        {
            var camera = Camera.main; var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas).ToArray();
            var texture = new RenderTexture(1280, 720, 24); texture.Create(); var pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = texture;
                foreach (var canvas in canvases)
                {
                    canvas.GetComponent<CanvasScaler>().enabled = false; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera;
                    canvas.planeDistance = camera.nearClipPlane + .001f; canvas.scaleFactor = 2f / 3;
                }
                yield return null; Canvas.ForceUpdateCanvases();
                foreach (var label in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None))
                { label.ForceMeshUpdate(); Assert.That(label.isTextOverflowing, Is.False, label.text); }
                camera.Render(); RenderTexture.active = texture; pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); pixels.Apply();
                Directory.CreateDirectory("Logs/Village"); File.WriteAllBytes("Logs/Village/" + name + ".png", pixels.EncodeToPNG());
            }
            finally
            {
                foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.GetComponent<CanvasScaler>().enabled = true; }
                camera.targetTexture = null; RenderTexture.active = previous; texture.Release(); Object.Destroy(texture); Object.Destroy(pixels);
            }
        }
    }
}
#endif
