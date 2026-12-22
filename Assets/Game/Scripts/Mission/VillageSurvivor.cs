using EchoesOfTheFog.Core;
using EchoesOfTheFog.Interaction;
using UnityEngine;
using UnityEngine.AI;

namespace EchoesOfTheFog.Mission
{
    [RequireComponent(typeof(Health), typeof(NavMeshAgent))]
    public sealed class VillageSurvivor : MonoBehaviour, IInteractable
    {
        private const float RepathInterval = .22f;
        private const float RepathDistance = .65f;

        [SerializeField] private Animator animator;
        private VillageRoute route;
        private Health health;
        private NavMeshAgent agent;
        private float nextPath;
        private bool following;
        private float previousHealth;
        private Vector3 followOffset;
        private Vector3 followHeading, followAnchor, anchorVelocity, lastDestination;
        private bool hasDestination;
        private Rigidbody playerBody;
        private HumanoidGrounding grounding;
        private string dialogue;
        public string DisplayName { get; private set; }
        public bool IsRescued { get; private set; }
        public bool IsFollowing => following && !health.IsDead;
        public bool CarriesKey { get; private set; }
        public string InteractionPrompt => $"[F] Nói chuyện với {DisplayName}";

        public void Configure(VillageRoute mission, string displayName, string rescueDialogue, bool carriesKey, Vector3 offset)
        {
            route = mission;
            playerBody = mission.player.GetComponent<Rigidbody>();
            DisplayName = displayName;
            dialogue = rescueDialogue;
            CarriesKey = carriesKey;
            followOffset = offset;
        }

        private void Awake()
        {
            health = GetComponent<Health>();
            agent = GetComponent<NavMeshAgent>();
            grounding = new HumanoidGrounding(animator);
        }
        private void OnEnable()
        {
            previousHealth = health.CurrentHealth;
            health.HealthChanged += OnHealthChanged;
            health.Died += OnDeath;
        }
        private void OnDisable()
        {
            health.HealthChanged -= OnHealthChanged;
            health.Died -= OnDeath;
        }

        private void OnHealthChanged(float current, float maximum)
        {
            if (current < previousHealth && current > 0 && following)
                animator.CrossFadeInFixedTime("Hit", .08f);
            previousHealth = current;
        }

        public bool CanInteract(GameObject actor) => route != null && actor == route.player.gameObject &&
            route.GateOpen && route.player.CanControl && !health.IsDead && !IsRescued &&
            (actor.transform.position - transform.position).sqrMagnitude <= 4;

        public void Interact(GameObject actor)
        {
            if (!CanInteract(actor)) return;
            IsRescued = true;
            route.OnSurvivorRescued(this, dialogue);
        }

        private void Update()
        {
            if (!IsRescued || health.IsDead || Time.timeScale <= 0) return;
            if (!following)
            {
                if (!NavMesh.SamplePosition(transform.position, out var start, 1.25f, agent.areaMask)) return;
                transform.position = start.position;
                agent.enabled = true;
                if (!agent.isOnNavMesh) { agent.enabled = false; return; }
                following = true;
                followHeading = route.player.transform.forward;
                followAnchor = route.player.transform.position;
                agent.autoBraking = true;
                agent.stoppingDistance = .42f;
                agent.angularSpeed = 270;
                agent.acceleration = 5;
                agent.avoidancePriority = followOffset.x < -.1f ? 40 : followOffset.x > .1f ? 48 : 56;
                animator.CrossFadeInFixedTime("Follow", .16f);
            }
            if (!agent.isOnNavMesh) return;

            Vector3 playerPosition = route.player.transform.position;
            Vector3 travel = Vector3.ProjectOnPlane(playerBody.linearVelocity, Vector3.up);
            if (travel.sqrMagnitude > .64f)
                followHeading = Vector3.RotateTowards(followHeading, travel.normalized, Time.deltaTime * 2.8f, 0);

            followAnchor = Vector3.SmoothDamp(followAnchor, playerPosition, ref anchorVelocity, .18f);
            float distance = Vector3.Distance(playerPosition, transform.position);
            float desiredSpeed = Mathf.Lerp(2, 4.5f, Mathf.InverseLerp(3.1f, 6.5f, distance));
            agent.speed = Mathf.MoveTowards(agent.speed, desiredSpeed, Time.deltaTime * 4);
            if (Time.time >= nextPath && !agent.pathPending && !agent.isOnOffMeshLink)
            {
                nextPath = Time.time + RepathInterval;
                Vector3 destination = followAnchor + Quaternion.LookRotation(followHeading) * followOffset;
                var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                bool found = NavMesh.SamplePosition(destination, out var hit, 1.35f, filter);
                // Keep a usable route while the formation slot briefly passes over an edge.
                if (!found && (!hasDestination || agent.pathStatus != NavMeshPathStatus.PathComplete ||
                    (lastDestination - followAnchor).sqrMagnitude > 16f))
                    found = NavMesh.SamplePosition(followAnchor, out hit, 1.35f, filter);

                if (found && (!hasDestination ||
                    (hit.position - lastDestination).sqrMagnitude > RepathDistance * RepathDistance))
                {
                    if (agent.SetDestination(hit.position))
                    {
                        hasDestination = true;
                        lastDestination = hit.position;
                    }
                }
            }
            float animationSpeed = Vector3.ProjectOnPlane(agent.velocity, Vector3.up).magnitude;
            animator.SetFloat("Speed", animationSpeed < .12f ? 0 : animationSpeed, .19f, Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (!health.IsDead) grounding.Align(transform, following && agent.isOnOffMeshLink);
        }

        private void OnDeath()
        {
            if (agent.enabled) agent.enabled = false;
            animator.CrossFadeInFixedTime("Death", .08f);
        }
    }
}
