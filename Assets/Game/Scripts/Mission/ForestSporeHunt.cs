using EchoesOfTheFog.Core;
using EchoesOfTheFog.Enemy;
using EchoesOfTheFog.Interaction;
using EchoesOfTheFog.Player;
using UnityEngine;
using UnityEngine.AI;

namespace EchoesOfTheFog.Mission
{
    public sealed class ForestSporeHunt : MonoBehaviour
    {
        private static readonly float[] EncounterDepths = { -9f, 10f, 20f, 20f, 29f, 29f, 38f, 38f, 46f, 46f };
        public static int RunnerCount => EncounterDepths.Length;
        [SerializeField] private ForestMission mission;
        [SerializeField] private RunnerBrain runnerPrefab;
        [SerializeField] private SporeSamplePickup sampleTemplate;
        private int spawned, carrier;
        private float nextSpawn;
        private NavMeshPath path;

        public int Killed { get; private set; }
        public bool HasSample { get; private set; }
        public SporeSamplePickup DroppedSample { get; private set; }
        public bool CanFinish => Killed == RunnerCount && HasSample;
        public Vector3? NextEncounter => spawned < RunnerCount ? EncounterPosition(EncounterDepths[spawned]) : null;

        private void Awake()
        {
            path = new NavMeshPath();
            carrier = Random.Range(0, RunnerCount);
        }

        private void Update()
        {
            if (spawned >= RunnerCount || spawned - Killed >= 2 || Time.time < nextSpawn ||
                (spawned > 0 && !mission.Player.HasWeapon) || !mission.Player.GetComponent<PlayerInputReader>().CanControl) return;

            var player = mission.Player.transform;
            var health = player.GetComponent<Health>();
            if (health.IsDead) return;
            Vector3 encounter = EncounterPosition(EncounterDepths[spawned]);
            float encounterRange = mission.Player.HasWeapon ? 8f : 5.5f;
            Vector3 offsetFromEncounter = Vector3.ProjectOnPlane(player.position - encounter, Vector3.up);
            if (offsetFromEncounter.sqrMagnitude > encounterRange * encounterRange)
            {
                // A player who passed the encounter while a spawn was on cooldown
                // can keep going toward the village instead of doubling back.
                if (!mission.Player.HasWeapon || offsetFromEncounter.z < 0 || Mathf.Abs(offsetFromEncounter.x) > 10f) return;
                encounter = EncounterPosition(player.position.z);
            }
            nextSpawn = Time.time + 1.6f;
            var agent = runnerPrefab.GetComponent<NavMeshAgent>();
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(player.position, out var destination, 3f, filter)) return;
            float side = spawned % 2 == 0 ? -1f : 1f;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector3 offset = Quaternion.Euler(0, attempt * 30f, 0) * new Vector3(side * 7f, 0, 2f);
                if (!NavMesh.SamplePosition(encounter + offset, out var spawn, 2.5f, filter) ||
                    (spawn.position - player.position).sqrMagnitude < 25f ||
                    !NavMesh.CalculatePath(spawn.position, destination.position, filter, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;

                var facing = Vector3.ProjectOnPlane(player.position - spawn.position, Vector3.up);
                var runner = Instantiate(runnerPrefab, spawn.position, Quaternion.LookRotation(facing), transform);
                runner.SetTarget(health);
                runner.SetPatrolPoints(new[] { player });
                bool carriesSample = spawned++ == carrier;
                runner.GetComponent<Health>().Died += () => OnRunnerDied(runner.transform.position, carriesSample, filter);
                return;
            }
        }

        private static Vector3 EncounterPosition(float z)
        {
            float x = Mathf.Sin((z + 18f) * .075f) * 3.4f + Mathf.Sin(z * .17f) * .8f;
            return new Vector3(x, .5f, z);
        }

        private void OnRunnerDied(Vector3 position, bool carriesSample, NavMeshQueryFilter filter)
        {
            Killed++;
            if (!carriesSample) return;
            if (NavMesh.SamplePosition(position, out var floor, 2f, filter))
                position = floor.position;
            DroppedSample = Instantiate(sampleTemplate, position + Vector3.up * .16f, Quaternion.identity, transform);
            DroppedSample.gameObject.SetActive(true);
            mission.Player.GetComponent<PlayerSupplies>()?.Notify("Runner đã đánh rơi mẫu bào tử");
        }

        public bool TryCollect(GameObject actor)
        {
            if (HasSample || actor != mission.Player.gameObject) return false;
            HasSample = true;
            DroppedSample = null;
            actor.GetComponent<PlayerSupplies>()?.Notify("Đã thu mẫu bào tử");
            return true;
        }
    }
}
