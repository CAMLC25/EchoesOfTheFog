using EchoesOfTheFog.Player;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.UI;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace EchoesOfTheFog.Mission
{
    public sealed class VillageRoute : MonoBehaviour
    {
        public PlayerInputReader player;
        public Transform bridgePivot, generatorTarget, clinicTarget;
        public NavMeshObstacle bridgeBlocker;
        public Collider bridgeFloor;
        public TMP_Text objectiveLabel, detailLabel, interactionLabel;
        public GameObject interactionPanel;
        public Light[] restoredLights;
        public bool PowerOn { get; private set; }
        public bool GateOpen { get; private set; }
        public bool AtClinic { get; private set; }
        [SerializeField] private VillageSurvivor sister, villager, secondVillager;
        [SerializeField] private Transform gateLeft, gateRight;
        [SerializeField] private Collider gateCollision;
        [SerializeField] private TMP_Text dialogueLabel;
        [SerializeField] private Interaction.VillageDeparture departure;
        public bool HasTruckKey { get; private set; }
        public bool HasSporeSample { get; private set; }
        public int RescuedCount { get; private set; }
        private float dialogueUntil;
        private float gateProgress;
        private Vector3 leftClosed, rightClosed;
        private float nextConversation;
        private int speaker;
        private static readonly string[] Conversation =
        {
            "Em gái Elena: Mọi người tránh xa cửa sổ nhé. Không biết chúng đang ở đâu quanh đây.",
            "Dân làng: Chìa khóa xe vẫn ở chỗ tôi. Nhưng chúng ta phải tìm cách ra khỏi đây trước đã.",
            "Dân làng thứ hai: Tôi nghe thấy tiếng động ở bên kia kênh. Có thứ gì đó đang tiến lại gần."
        };
        private void Awake()
        {
            bridgeFloor.enabled = true;
            if (gateLeft != null && gateRight != null)
            {
                leftClosed = gateLeft.localPosition;
                rightClosed = gateRight.localPosition;
            }
            nextConversation = Time.time + 2;
            foreach (var light in restoredLights) light.enabled = false;
            if (sister != null)
                sister.Configure(this, "em gái Elena", "Elena! Em biết chị sẽ đến. Em đi cùng chị!", false, new Vector3(-.85f, 0, -1.8f));
            if (villager != null)
                villager.Configure(this, "dân làng giữ chìa khóa", "Đây là chìa khóa xe. Tôi sẽ đi cùng cô. Đừng bỏ lại những người khác!", true, new Vector3(.85f, 0, -2.15f));
            if (secondVillager != null)
                secondVillager.Configure(this, "dân làng thứ hai", "Tôi sẵn sàng rồi. Cô dẫn đường đi!", false, new Vector3(0, 0, -3.05f));
        }

        private void Start()
        {
            HasSporeSample = CampaignProgress.RestoreVillageEntry(player.GetComponent<PlayerEquipment>());
        }

        internal void OnSurvivorRescued(VillageSurvivor survivor, string dialogue)
        {
            RescuedCount++;
            HasTruckKey |= survivor.CarriesKey;
            if (dialogueLabel == null) return;
            dialogueLabel.text = dialogue;
            dialogueLabel.transform.parent.gameObject.SetActive(true);
            dialogueUntil = Time.time + 5;
        }
        public bool ActivatePower()
        {
            if (PowerOn || !player.CanControl || player.GetComponent<Core.Health>().IsDead) return false;
            PowerOn = true;
            foreach (var light in restoredLights) light.enabled = true;
            return true;
        }

        public bool CanDepart => GateOpen && HasTruckKey && RescuedCount == 3 &&
            player.CanControl && !player.GetComponent<Health>().IsDead;

        public VillageSurvivor[] GetParty() => new[] { sister, villager, secondVillager };
        private void Update()
        {
            if (departure != null && departure.Escaping) return;
            if (PowerOn && !GateOpen)
            {
                gateProgress = Mathf.Min(1, gateProgress + Time.deltaTime / 2);
                float travel = Mathf.SmoothStep(0, 2.25f, gateProgress);
                if (gateLeft != null && gateRight != null)
                {
                    gateLeft.localPosition = leftClosed + Vector3.left * travel;
                    gateRight.localPosition = rightClosed + Vector3.right * travel;
                }
                if (gateProgress >= 1)
                {
                    GateOpen = true;
                    player.GetComponent<PlayerSupplies>()?.Notify("Đã khôi phục nguồn điện. Cổng đã mở.");
                    if (gateCollision != null) gateCollision.enabled = false;
                    bridgeBlocker.enabled = false;
                }
            }
            if (GateOpen && Vector3.Distance(player.transform.position, clinicTarget.position) < 3) AtClinic = true;
            var target = PowerOn ? clinicTarget : generatorTarget;
            objectiveLabel.text = AtClinic ? "Đã tới trạm y tế Blackwood" : !PowerOn ? "Tìm và sửa máy phát điện" : !GateOpen ? "Đã sửa điện. Cổng đang mở" : "Qua cầu, tìm trạm y tế";
            detailLabel.text = AtClinic ? "Khu trú ẩn của người sống sót" : $"{(PowerOn ? "Trạm y tế" : "Máy phát điện")} - {Mathf.CeilToInt(Vector3.Distance(player.transform.position, target.position))} m";
            if ((AtClinic || RescuedCount > 0) && sister != null && villager != null)
            {
                int total = secondVillager == null ? 2 : 3;
                objectiveLabel.text = RescuedCount == total ? "Đã cứu cả nhóm" : "Tìm và đưa cả ba người sống sót ra ngoài";
                detailLabel.text = $"Đã cứu {RescuedCount}/{total} người · {(HasTruckKey ? "Có chìa khóa xe" : "Tìm chìa khóa xe")}";
                if (CanDepart && departure != null)
                {
                    objectiveLabel.text = departure.AmbushStarted ? "Bảo vệ cả nhóm trên đường đến xe" : "Đưa cả nhóm rời khỏi trạm y tế";
                    detailLabel.text = $"Xe thoát hiểm - {Mathf.CeilToInt(Vector3.Distance(player.transform.position, departure.transform.position))} m";
                }
            }
            if (dialogueLabel != null && Time.time >= dialogueUntil)
            {
                dialogueLabel.transform.parent.gameObject.SetActive(false);
                if (secondVillager != null && RescuedCount == 0 && Time.time >= nextConversation &&
                    Vector3.Distance(player.transform.position, secondVillager.transform.position) < 4)
                {
                    dialogueLabel.text = Conversation[speaker++ % Conversation.Length];
                    dialogueLabel.transform.parent.gameObject.SetActive(true);
                    dialogueUntil = Time.time + 3;
                    nextConversation = Time.time + 5;
                }
            }
            string prompt = player.GetComponent<Interaction.PlayerInteractor>().CurrentPrompt;
            interactionPanel.SetActive(!string.IsNullOrEmpty(prompt)); interactionLabel.text = prompt;
        }
    }
}
