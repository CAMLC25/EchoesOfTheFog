using System.Collections.Generic;
using System.Linq;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Enemy;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.Player;
using EchoesOfTheFog.UI;
using UnityEngine;
using UnityEngine.AI;

namespace EchoesOfTheFog.Interaction
{
    public sealed class VillageDeparture : MonoBehaviour, IInteractable
    {
        public VillageRoute route;
        public ForestGameFlow flow;
        public RunnerBrain runnerPrefab;
        public RunnerBrain tankerPrefab;
        public Transform vehicle, exit, clinicDoor;
        public Camera escapeCamera;
        public GameObject victoryPanel;
        [SerializeField] private GameObject escortPatrol;
        [SerializeField] private AudioSource engineAudio;
        private bool enginePaused;
        private VillageSurvivor[] party;
        private static readonly float[] EncounterDepths = { 88f, 72f, 55f, 34f };
        private readonly int[] encounterSpawns = new int[EncounterDepths.Length];
        private readonly List<RunnerBrain> attackers = new List<RunnerBrain>();
        private float nextSpawn;
        private NavMeshPath spawnPath;
        public bool AmbushStarted { get; private set; }
        public bool Escaping { get; private set; }
        private float speed;
        private float engineSpeed;
        private float engineVolume = .19f;
        private bool finished;
        private PlayerCameraRig view;
        public bool PartyAtVehicle => party.All(survivor => survivor.IsFollowing &&
            (survivor.transform.position - transform.position).sqrMagnitude < 25f);
        public string InteractionPrompt => PartyAtVehicle ? "[F] Lên xe thoát khỏi Blackwood" : "Chờ cả nhóm tập trung tại xe";
        public bool CanInteract(GameObject actor) => actor == route.player.gameObject && route.CanDepart && AmbushStarted && !Escaping;

        private void Start()
        {
            party = route.GetParty();
            view = route.player.GetComponent<PlayerCameraRig>();
            spawnPath = new NavMeshPath();
        }

        private void Update()
        {
            UpdateEngineAudio();
            if (flow.State != ForestPlayState.Playing || Escaping) return;
            var casualty = party.FirstOrDefault(survivor => survivor != null && survivor.IsRescued && survivor.GetComponent<Health>().IsDead);
            if (casualty != null)
            {
                flow.FailEscort(casualty);
                return;
            }
            if (!route.CanDepart) return;

            if (escortPatrol != null && !escortPatrol.activeSelf)
                escortPatrol.SetActive(true);

            if (!AmbushStarted)
            {
                if (!party.All(survivor => survivor.IsFollowing && survivor.transform.position.z < clinicDoor.position.z)) return;
                AmbushStarted = true;
                route.player.GetComponent<PlayerSupplies>()?.Notify("Phục kích! Bảo vệ cả nhóm trên đường đến xe.");
            }
            if (Time.time >= nextSpawn)
                TrySpawnEncounter();
        }

        private void TrySpawnEncounter()
        {
            var player = route.player.transform;
            if (attackers.Count(enemy => enemy != null && enemy.isActiveAndEnabled && enemy.State != RunnerState.Dead) >= 2)
                return;

            for (int encounter = 0; encounter < EncounterDepths.Length; encounter++)
            {
                int slot = encounterSpawns[encounter];
                var center = new Vector3(0, 0, EncounterDepths[encounter]);
                if (slot >= 2 || Vector3.ProjectOnPlane(player.position - center, Vector3.up).sqrMagnitude > 12f * 12f)
                    continue;

                bool heavy = tankerPrefab != null && encounter != 2 && slot == 1;
                var prefab = heavy ? tankerPrefab : runnerPrefab;
                var agent = prefab.GetComponent<NavMeshAgent>();
                var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = NavMesh.AllAreas };
                nextSpawn = Time.time + 1.6f;
                float side = slot == 0 ? -1f : 1f;
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    var offset = Quaternion.Euler(0, attempt * 30f, 0) * new Vector3(side * 8f, 0, 2f);
                    if (!NavMesh.SamplePosition(center + offset, out var spawn, 2.5f, filter) ||
                        (spawn.position - player.position).sqrMagnitude < 25f ||
                        party.Any(member => (member.transform.position - spawn.position).sqrMagnitude < 16f)) continue;
                    var survivor = party.OrderBy(member => (member.transform.position - spawn.position).sqrMagnitude).First();
                    if (!NavMesh.SamplePosition(survivor.transform.position, out var target, 2f, filter) ||
                        !NavMesh.CalculatePath(spawn.position, target.position, filter, spawnPath) ||
                        spawnPath.status != NavMeshPathStatus.PathComplete) continue;
                    var runner = Instantiate(prefab, spawn.position, Quaternion.LookRotation(Vector3.ProjectOnPlane(survivor.transform.position - spawn.position, Vector3.up)));
                    runner.name = heavy ? "Escort Tanker" : "Escort Runner";
                    runner.SetTarget(survivor.GetComponent<Health>());
                    runner.SetPatrolPoints(new[] { survivor.transform });
                    attackers.Add(runner);
                    encounterSpawns[encounter]++;
                    return;
                }
            }
        }

        public void Interact(GameObject actor)
        {
            if (!CanInteract(actor) || !PartyAtVehicle || (actor.transform.position - transform.position).sqrMagnitude > 6.25f) return;
            Escaping = true;
            if (engineAudio != null) engineAudio.Play();
            route.player.IsDriving = true;
            route.interactionLabel.text = "QUAN SÁT: Chuột · DI CHUYỂN: W/S · ĐIỀU HƯỚNG: A/D";
            ((RectTransform)route.interactionPanel.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 760);
            route.interactionPanel.SetActive(true);
            foreach (var survivor in party) survivor.gameObject.SetActive(false);
            foreach (var renderer in route.player.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            foreach (var collider in route.player.GetComponentsInChildren<Collider>()) collider.enabled = false;
            route.player.GetComponent<Rigidbody>().isKinematic = true;
            vehicle.GetComponent<Collider>().enabled = false;
            route.objectiveLabel.text = "Lái xe vượt qua cổng Blackwood";
            route.detailLabel.text = "Cả ba người sống sót đã lên xe";
            view.SetViewAngles(vehicle.eulerAngles.y, 15);
            escapeCamera.enabled = true;
            UpdateDriveCamera();
        }

        private void FixedUpdate()
        {
            if (!Escaping || finished || flow.State != ForestPlayState.Playing) return;
            Vector2 input = route.player.Move;
            speed = Mathf.MoveTowards(speed, input.y >= 0 ? input.y * 7f : input.y * 2.8f, Time.fixedDeltaTime * 5f);
            Quaternion rotation = vehicle.rotation * Quaternion.Euler(0, input.x * speed * 10f * Time.fixedDeltaTime, 0);
            Vector3 delta = rotation * Vector3.forward * (speed * Time.fixedDeltaTime);
            Vector3 next = vehicle.position + delta;
            engineSpeed = 0f;
            bool clear = !Physics.BoxCast(vehicle.position + Vector3.up * .92f, new Vector3(.9f, .48f, 1.95f),
                delta.normalized, rotation, delta.magnitude + .08f, ~LayerMask.GetMask("Player", "Enemy", "Interactable"), QueryTriggerInteraction.Ignore);
            if (delta.sqrMagnitude > .00001f && clear && Physics.Raycast(next + Vector3.up * 1.1f, Vector3.down, out var ground, 1.8f,
                ~LayerMask.GetMask("Player", "Enemy", "Interactable"), QueryTriggerInteraction.Ignore))
            {
                next.y = ground.point.y;
                vehicle.SetPositionAndRotation(next, rotation);
                route.player.transform.position = vehicle.position;
                engineSpeed = Mathf.Abs(speed);
            }
            else if (!clear) speed = 0;

            if (vehicle.position.z > exit.position.z || Mathf.Abs(vehicle.position.x - exit.position.x) > 2.1f) return;
            finished = true;
            if (engineAudio != null) engineAudio.Stop();
            if (!CampaignProgress.Complete(2))
                victoryPanel.transform.Find("Card/Description").GetComponent<TMPro.TMP_Text>().text +=
                    "\nChưa thể lưu kết quả.";
            route.interactionPanel.SetActive(false);
            flow.CompleteLevel();
            victoryPanel.SetActive(true);
            var menuButton = victoryPanel.GetComponentInChildren<UnityEngine.UI.Button>();
            if (menuButton != null && UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(menuButton.gameObject);
        }

        private void OnDisable()
        {
            if (engineAudio != null) engineAudio.Stop();
            enginePaused = false;
        }

        private void UpdateEngineAudio()
        {
            if (engineAudio == null || !Escaping || finished) return;
            bool paused = flow.State != ForestPlayState.Playing;
            if (paused != enginePaused)
            {
                enginePaused = paused;
                if (paused) engineAudio.Pause();
                else engineAudio.UnPause();
            }
            if (paused) return;
            float movement = Mathf.Clamp01(engineSpeed / 7f);
            engineAudio.pitch = Mathf.MoveTowards(engineAudio.pitch, Mathf.Lerp(.87f, 1.14f, movement), Time.deltaTime * 1.5f);
            engineVolume = Mathf.MoveTowards(engineVolume, Mathf.Lerp(.19f, .43f, movement), Time.deltaTime * 1.5f);
            engineAudio.volume = engineVolume * GameAudioLevels.Get(AudioChannel.Effects);
        }

        private void LateUpdate()
        {
            if (Escaping && !finished) UpdateDriveCamera();
        }

        private void UpdateDriveCamera()
        {
            Vector3 target = vehicle.position + Vector3.up * 1.65f;
            Vector3 lookDirection = Quaternion.Euler(view.Pitch, view.Yaw, 0) * Vector3.forward;
            Vector3 offset = -lookDirection * 6.8f + Vector3.up * 1.1f;
            float distance = offset.magnitude;
            if (Physics.SphereCast(target, .25f, offset.normalized, out var hit, distance,
                ~LayerMask.GetMask("Player", "Enemy", "Interactable"), QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(.6f, hit.distance - .18f);
            escapeCamera.transform.position = target + offset.normalized * distance;
            escapeCamera.transform.LookAt(target + lookDirection * 2);
        }
    }
}
