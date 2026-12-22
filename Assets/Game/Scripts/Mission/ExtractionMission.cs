using System.Collections;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Enemy;
using EchoesOfTheFog.Interaction;
using EchoesOfTheFog.Player;
using EchoesOfTheFog.UI;
using TMPro;
using UnityEngine;

namespace EchoesOfTheFog.Mission
{
    public sealed class ExtractionMission : MonoBehaviour, IInteractable
    {
        public const float DefenseDuration = 45f;
        public PlayerInputReader player;
        public ForestGameFlow flow;
        public RunnerBrain runnerPrefab;
        public Transform[] spawnPoints;
        public Transform truck, getaway, gate;
        public Camera escapeCamera;
        public GameObject survivors, victoryPanel;
        public TMP_Text objectiveLabel, detailLabel, promptLabel, resultLabel;
        public bool Defending { get; private set; }
        public bool ReadyToLeave { get; private set; }
        private float endTime, nextWave;
        private int wave;
        private int defeated;
        private bool leaving;
        private Health playerHealth;
        private PlayerInteractor interactor;

        public string InteractionPrompt => ReadyToLeave ? "[F] Lên xe rời Blackwood" : "[F] Dùng chìa khóa khởi động xe";

        private void Awake()
        {
            playerHealth = player.GetComponent<Health>();
            interactor = player.GetComponent<PlayerInteractor>();
        }

        public bool CanInteract(GameObject actor) => actor == player.gameObject && player.CanControl &&
            !playerHealth.IsDead && !Defending && !leaving;

        public void Interact(GameObject actor)
        {
            if (!CanInteract(actor)) return;
            if (ReadyToLeave)
            {
                leaving = true;
                StartCoroutine(Escape());
                return;
            }

            survivors.SetActive(false);
            Defending = true;
            endTime = Time.time + DefenseDuration;
            nextWave = Time.time + 2f;
        }

        private void Update()
        {
            if (leaving || playerHealth.IsDead || Time.timeScale <= 0) return;
            if (Defending && Time.time >= endTime)
            {
                Defending = false;
                ReadyToLeave = true;
            }
            if (Defending && Time.time >= nextWave) SpawnWave();

            objectiveLabel.text = Defending ? "Bảo vệ xe tải" : ReadyToLeave ? "Lên xe rời Blackwood" : "Tập kết tại xe tải";
            detailLabel.text = Defending ? $"ĐỘNG CƠ KHỞI ĐỘNG TRONG  {Mathf.CeilToInt(endTime - Time.time):00}s"
                : ReadyToLeave ? "Động cơ đã sẵn sàng" : "Cả nhóm đang đợi · Đã có chìa khóa xe";
            promptLabel.text = interactor.CurrentPrompt;
            promptLabel.transform.parent.gameObject.SetActive(promptLabel.text.Length > 0);
        }

        private void SpawnWave()
        {
            int count = Mathf.Min(3, 1 + wave / 2);
            for (int i = 0; i < count; i++)
            {
                Transform entry = spawnPoints[(wave + i) % spawnPoints.Length];
                var runner = Instantiate(runnerPrefab, entry.position, entry.rotation);
                runner.SetTarget(playerHealth);
                runner.SetPatrolPoints(new[] { transform });
                runner.GetComponent<Health>().Died += () => defeated++;
            }
            wave++;
            nextWave = Time.time + 9f;
        }

        private IEnumerator Escape()
        {
            flow.CompleteLevel();
            foreach (var renderer in player.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            escapeCamera.enabled = true;
            promptLabel.transform.parent.gameObject.SetActive(false);
            var start = truck.position;
            var gateStart = gate.localPosition;
            float elapsed = 0;
            while (elapsed < 3.1f)
            {
                elapsed += Time.unscaledDeltaTime;
                gate.localPosition = gateStart + Vector3.up * (3.4f * Mathf.Clamp01(elapsed / .7f));
                float travel = Mathf.Clamp01((elapsed - .45f) / 2.6f);
                truck.position = Vector3.Lerp(start, getaway.position, travel * travel);
                escapeCamera.transform.LookAt(truck.position + Vector3.up * 1.2f);
                yield return null;
            }
            resultLabel.text = $"3 người sống sót đã rời Blackwood\n45 giây phòng thủ · Hạ {defeated} Runner\nTiến trình đã lưu";
            victoryPanel.SetActive(true);
        }
    }
}
