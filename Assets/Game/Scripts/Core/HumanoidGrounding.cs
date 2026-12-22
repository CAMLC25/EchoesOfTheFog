using UnityEngine;

namespace EchoesOfTheFog.Core
{
    // Correct the rendered rig without moving its navigation or collision root.
    internal sealed class HumanoidGrounding
    {
        private static readonly int GroundMask = ~LayerMask.GetMask("Player", "Enemy", "Interactable");
        private readonly Transform model;
        private readonly Transform leftFoot;
        private readonly Transform rightFoot;
        private readonly Vector3 restPosition;
        private float offset;

        public HumanoidGrounding(Animator animator)
        {
            model = animator.transform;
            restPosition = model.localPosition;
            if (animator.isHuman)
            {
                leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            }
        }

        public void Align(Transform root, bool traversingLink)
        {
            if (leftFoot == null || rightFoot == null || traversingLink || Time.deltaTime <= 0) return;
            if (!Physics.Raycast(root.position + Vector3.up * .4f, Vector3.down, out var ground, .95f,
                GroundMask, QueryTriggerInteraction.Ignore)) return;

            // Measure the same foot contact height through idle, walk and run blends.
            float footHeight = Mathf.Min(leftFoot.position.y, rightFoot.position.y);
            float appliedOffset = model.localPosition.y - restPosition.y;
            float target = Mathf.Clamp(appliedOffset + ground.point.y + .07f - footHeight, -.38f, .25f);
            offset = Mathf.Lerp(offset, target, 1 - Mathf.Exp(-22 * Time.deltaTime));
            model.localPosition = restPosition + Vector3.up * offset;
        }
    }
}
