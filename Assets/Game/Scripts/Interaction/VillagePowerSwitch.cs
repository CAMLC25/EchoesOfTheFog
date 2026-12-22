using EchoesOfTheFog.Core;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.Player;
using UnityEngine;

namespace EchoesOfTheFog.Interaction
{
    public sealed class VillagePowerSwitch : MonoBehaviour, IInteractable
    {
        public VillageRoute route;
        private PlayerInputReader repairer;
        private Animator animator;
        private static readonly int Fixing = Animator.StringToHash("Fixing");
        private static readonly int FixingState = Animator.StringToHash("Base Layer.Fixing");
        private float RepairProgress
        {
            get
            {
                if (animator == null) return 0;
                var state = animator.GetCurrentAnimatorStateInfo(0);
                return state.shortNameHash == Fixing ? Mathf.Clamp01(state.normalizedTime) : 0;
            }
        }
        public string InteractionPrompt => repairer == null
            ? "[F] Sửa máy phát điện"
            : $"Đang sửa máy phát điện · {Mathf.FloorToInt(RepairProgress * 100)}%";
        public bool CanInteract(GameObject actor) => route != null && actor == route.player.gameObject && !route.PowerOn
            && isActiveAndEnabled && actor.GetComponent<PlayerInputReader>().CanControl && !actor.GetComponent<Health>().IsDead
            && Vector3.Distance(actor.transform.position + Vector3.up, transform.position) < 2.2f;
        public void Interact(GameObject actor)
        {
            if (repairer != null || !CanInteract(actor) || !actor.GetComponent<PlayerMotor>().IsGrounded) return;
            repairer = actor.GetComponent<PlayerInputReader>();
            animator = actor.GetComponentInChildren<Animator>();
            repairer.SetRepairTarget(transform);
            if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Fixing)
                animator.Play(FixingState, 0, 0f);
        }

        private void Update()
        {
            if (repairer == null || Time.timeScale <= 0) return;
            if (!CanInteract(repairer.gameObject))
            {
                EndRepair();
                return;
            }
            if (RepairProgress < 1f) return;
            EndRepair();
            route.ActivatePower();
        }

        private void OnDisable() => EndRepair();

        private void EndRepair()
        {
            if (repairer != null) repairer.SetRepairTarget(null);
            repairer = null;
            animator = null;
        }
    }
}
