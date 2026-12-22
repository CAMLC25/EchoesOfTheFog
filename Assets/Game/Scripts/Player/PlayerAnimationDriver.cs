using EchoesOfTheFog.Combat;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Enemy;
using UnityEngine;

namespace EchoesOfTheFog.Player
{
    [RequireComponent(typeof(PlayerMotor), typeof(Health))]
    public sealed class PlayerAnimationDriver : MonoBehaviour
    {
        private const float PunchImpactTime = .42f;
        private const float PunchDamage = 15f;
        private const float PunchReach = 1.45f;
        [SerializeField] private Animator animator;
        private Rigidbody body;
        private PlayerMotor motor;
        private Health health;
        private HitscanRifle rifle;
        private PlayerCameraRig view;
        private PlayerInputReader input;
        private PlayerSound sound;
        private int punchMask;
        private bool punchPending;
        private bool punchRequested;
        private float previousHealth;
        private bool wasGrounded = true, unarmedJump;
        private float airborneTime;
        private float lastAirPhase;
        private static readonly int MoveX = Animator.StringToHash("MoveX"), MoveY = Animator.StringToHash("MoveY"),
            Grounded = Animator.StringToHash("Grounded"), Dead = Animator.StringToHash("Dead"),
            Reloading = Animator.StringToHash("Reloading"), Fire = Animator.StringToHash("Fire"), Hit = Animator.StringToHash("Hit");
        private static readonly int HookPunch = Animator.StringToHash("HookPunch"), BodyHit = Animator.StringToHash("BodyHit"),
            PunchState = Animator.StringToHash("Hook Punch"), BodyHitState = Animator.StringToHash("Hit To Body");
        private static readonly int Bandaging = Animator.StringToHash("Bandaging");
        internal bool IsPunching => punchRequested || IsInAction(PunchState);

        private void Awake()
        {
            body = GetComponent<Rigidbody>(); motor = GetComponent<PlayerMotor>();
            health = GetComponent<Health>(); rifle = GetComponent<HitscanRifle>(); previousHealth = health.CurrentHealth;
            view = GetComponent<PlayerCameraRig>();
            input = GetComponent<PlayerInputReader>();
            sound = GetComponent<PlayerSound>();
            punchMask = ~LayerMask.GetMask("Player", "Interactable", "Ignore Raycast");
            if (animator == null || animator.runtimeAnimatorController == null)
            { Debug.LogError("PlayerAnimationDriver needs the character Animator and controller.", this); enabled = false; }
        }
        private void OnEnable()
        {
            if (health != null)
            {
                health.HealthChanged += OnHealthChanged;
                health.EnemyHitSurvived += OnEnemyHit;
            }
            if (rifle != null) rifle.ShotFired += OnShot;
        }
        private void OnDisable()
        {
            if (health != null)
            {
                health.HealthChanged -= OnHealthChanged;
                health.EnemyHitSurvived -= OnEnemyHit;
            }
            if (rifle != null) rifle.ShotFired -= OnShot;
            punchRequested = punchPending = false;
        }
        private void Update()
        {
            Vector3 local = transform.InverseTransformDirection(body.linearVelocity) / motor.WalkSpeed;
            animator.SetFloat(MoveX, health.IsDead ? 0 : local.x, 0.12f, Time.deltaTime);
            animator.SetFloat(MoveY, health.IsDead ? 0 : local.z, 0.12f, Time.deltaTime);
            animator.SetFloat("MoveSpeed", health.IsDead ? 0 : new Vector2(local.x, local.z).magnitude, 0.12f, Time.deltaTime);
            animator.SetBool(Grounded, motor.IsGrounded);
            animator.SetBool(Dead, health.IsDead);
            bool inFirePose = rifle != null && rifle.IsInFirePose;
            bool aiming = view != null && view.IsAiming;
            animator.SetBool("Aiming", aiming || inFirePose);
            bool repairing = input != null && input.IsRepairing && !health.IsDead;
            animator.SetBool("Repairing", repairing);
            animator.SetBool(Bandaging, input != null && input.IsBandaging && !health.IsDead);
            bool armed = !repairing && rifle != null && rifle.IsEquipped && rifle.isActiveAndEnabled;
            animator.SetFloat("Armed", armed ? 1 : 0);
            UpdatePunch(armed);
            float jumpPhase = Mathf.Clamp01(.5f - body.linearVelocity.y / (2 * motor.JumpSpeed));
            if (!motor.IsGrounded)
            {
                if (wasGrounded)
                {
                    airborneTime = 0;
                    unarmedJump = body.linearVelocity.y > 1;
                }
                airborneTime += Time.deltaTime;
                float normalFlight = 2 * motor.JumpSpeed / Mathf.Abs(Physics.gravity.y);
                lastAirPhase = unarmedJump
                    ? Mathf.Lerp(.04f, .96f, Mathf.Clamp01(airborneTime / normalFlight))
                    : Mathf.Lerp(.52f, .86f, Mathf.Clamp01(-body.linearVelocity.y / motor.JumpSpeed));
            }
            // Keep the last airborne pose while the Animator blends back to grounded locomotion.
            wasGrounded = motor.IsGrounded;
            animator.SetFloat("JumpPhase", armed ? jumpPhase : lastAirPhase);
            animator.SetBool(Reloading, rifle != null && rifle.IsReloading);
            if (rifle != null && rifle.IsReloading) animator.ResetTrigger(Fire);
            float upperWeight = !armed || health.IsDead || (!motor.IsGrounded && !aiming && !inFirePose && !(rifle != null && rifle.IsReloading)) ? 0 : 1;
            animator.SetLayerWeight(1, !armed || health.IsDead ? 0 : Mathf.MoveTowards(animator.GetLayerWeight(1), upperWeight, Time.deltaTime * 10));
        }
        private void OnShot() { if (animator != null) animator.SetTrigger(Fire); }

        private bool IsInAction(int state) => animator != null && animator.isActiveAndEnabled
            && (animator.GetCurrentAnimatorStateInfo(0).shortNameHash == state ||
                (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == state));

        private void UpdatePunch(bool armed)
        {
            if (Time.timeScale <= 0) return;
            if (armed || health.IsDead || input.IsRepairing || input.IsBandaging || input.IsDriving || !motor.IsGrounded)
            {
                CancelPunch();
                return;
            }
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (IsInAction(PunchState))
            {
                punchRequested = false;
                if (!punchPending || state.shortNameHash != PunchState || state.normalizedTime < PunchImpactTime) return;
                punchPending = false;
                Punch();
                return;
            }
            if (punchRequested || IsInAction(BodyHitState) || !input.FirePressed) return;
            punchRequested = punchPending = true;
            body.rotation = Quaternion.Euler(0, view.Yaw, 0);
            animator.SetTrigger(HookPunch);
            sound?.PunchSwing();
        }

        private void Punch()
        {
            Vector3 origin = body.position + Vector3.up * 1.2f;
            Vector3 forward = body.rotation * Vector3.forward;
            if (!Physics.SphereCast(origin, .24f, forward, out var hit, PunchReach, punchMask, QueryTriggerInteraction.Ignore)) return;
            var enemy = hit.collider.GetComponentInParent<RunnerBrain>();
            if (enemy != null)
            {
                enemy.GetComponent<Health>().TakeDamage(PunchDamage);
                sound?.PunchHit();
            }
        }

        private void CancelPunch()
        {
            if (punchRequested) animator.ResetTrigger(HookPunch);
            punchRequested = punchPending = false;
        }

        private void OnEnemyHit()
        {
            if (animator == null || (rifle != null && rifle.IsEquipped) || input.IsRepairing || input.IsBandaging || input.IsDriving || !motor.IsGrounded) return;
            CancelPunch();
            if (!IsInAction(BodyHitState)) animator.SetTrigger(BodyHit);
        }

        private void OnHealthChanged(float current, float maximum)
        {
            if (current < previousHealth && current > 0 && !input.IsBandaging && !(rifle != null && rifle.IsReloading) && animator != null) animator.SetTrigger(Hit);
            previousHealth = current;
        }
    }
}
