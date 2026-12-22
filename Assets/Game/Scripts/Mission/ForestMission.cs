using System;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Player;
using UnityEngine;

namespace EchoesOfTheFog.Mission
{
    public enum ForestObjective { FindCrossing, ReachVillage, Completed }

    public sealed class ForestMission : MonoBehaviour
    {
        [SerializeField] private PlayerEquipment player;
        [SerializeField] private Transform crossingTarget, villageTarget;
        [SerializeField] private ForestSporeHunt sporeHunt;
        public PlayerEquipment Player => player;
        public ForestObjective Objective { get; private set; }
        public bool CheckpointSaved { get; private set; }
        public event Action<ForestObjective> ObjectiveChanged;
        public const string OpeningObjective = "Tìm đường vào làng Blackwood";
        public const string SporeObjective = "Tìm mẫu bào tử";
        public ForestSporeHunt SporeHunt => sporeHunt;
        public string ObjectiveText => Objective == ForestObjective.Completed ? "Đã tới cổng làng Blackwood" : OpeningObjective;
        public Transform CurrentTarget => Objective == ForestObjective.FindCrossing ? crossingTarget : Objective == ForestObjective.ReachVillage ? villageTarget : null;
        private void Awake() => Objective = crossingTarget != null ? ForestObjective.FindCrossing : ForestObjective.ReachVillage;

        private void Update()
        {
            if (Objective != ForestObjective.FindCrossing || player.GetComponent<Health>().IsDead) return;
            Vector3 delta = Vector3.ProjectOnPlane(crossingTarget.position - player.transform.position, Vector3.up);
            if (delta.sqrMagnitude > 9f) return;
            Objective = ForestObjective.ReachVillage;
            ObjectiveChanged?.Invoke(Objective);
        }
        public bool ReachVillage(PlayerEquipment actor)
        {
            if (actor != player || Objective == ForestObjective.Completed || actor.GetComponent<Health>().IsDead) return false;
            if (sporeHunt != null && !sporeHunt.CanFinish) return false;
            CheckpointSaved = CampaignProgress.CompleteForest(actor, sporeHunt != null && sporeHunt.HasSample);
            Objective = ForestObjective.Completed; ObjectiveChanged?.Invoke(Objective); return true;
        }
    }
}
