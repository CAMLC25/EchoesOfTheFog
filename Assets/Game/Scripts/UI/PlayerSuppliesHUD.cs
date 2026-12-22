using EchoesOfTheFog.Combat;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using EchoesOfTheFog.Core;

namespace EchoesOfTheFog.UI
{
    public sealed class PlayerSuppliesHUD : MonoBehaviour
    {
        public PlayerSupplies supplies;
        public HitscanRifle rifle;
        public TMP_Text inventoryLabel, feedbackLabel;
        public GameObject inventoryPanel;
        [SerializeField] private GameObject vitalsPanel;
        [SerializeField] private TMP_Text healthText, staminaText, reticle;
        [SerializeField] private TMP_Text sporeStatusLabel;
        [SerializeField] private Image healthBar, staminaBar;
        [SerializeField] private CanvasGroup feedbackCard;
        private float feedbackUntil;
        private string feedbackMessage;
        private ForestMission mission;
        private VillageRoute village;
        private Health health;
        private PlayerStamina stamina;
        private PlayerInputReader input;
        private void OnEnable() { if (supplies != null) supplies.Feedback += OnFeedback; }
        private void Start()
        {
            mission = FindFirstObjectByType<ForestMission>();
            village = FindFirstObjectByType<VillageRoute>();
            if (village != null && sporeStatusLabel != null && !village.HasSporeSample)
            {
                // VillageRoute restores the checkpoint in Start. Resolve its HUD layout after all Start callbacks.
                StartCoroutine(AdjustVillageInventory());
            }
            health = supplies.GetComponent<Health>();
            stamina = supplies.GetComponent<PlayerStamina>();
            input = supplies.GetComponent<PlayerInputReader>();
        }
        private System.Collections.IEnumerator AdjustVillageInventory()
        {
            yield return null;
            if (village.HasSporeSample) yield break;
            var panel = (RectTransform)inventoryPanel.transform;
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 110);
            var icon = panel.Find("Spore icon");
            if (icon != null) icon.gameObject.SetActive(false);
        }
        private void OnDisable() { if (supplies != null) supplies.Feedback -= OnFeedback; }
        private void OnFeedback(string message) { feedbackMessage = message; feedbackUntil = Time.unscaledTime + 2.5f; }
        private void Update()
        {
            bool completed = mission != null && mission.Objective == ForestObjective.Completed;
            bool showOnFoot = !completed && !input.IsDriving;
            inventoryPanel.SetActive(showOnFoot);
            bool healing = supplies.HealingRemaining > 0;
            bool showFeedback = showOnFoot && (healing || Time.unscaledTime < feedbackUntil);
            if (showFeedback)
                feedbackLabel.text = healing ? $"Đang hồi máu · {Mathf.CeilToInt(supplies.HealingRemaining)}s" : feedbackMessage;
            feedbackLabel.gameObject.SetActive(showFeedback);
            if (feedbackCard != null)
                feedbackCard.alpha = showFeedback ? (healing ? 1 : Mathf.Clamp01((feedbackUntil - Time.unscaledTime) / .28f)) : 0;
            string weapon = !rifle.OwnsWeapon ? "Chưa có súng" : rifle.IsReloading ? "Đang nạp đạn…"
                : rifle.IsEquipped ? $"Đạn   {rifle.Loaded} / {rifle.Reserve}" : $"[1] Rút súng   ·   {rifle.Loaded} / {rifle.Reserve}";
            inventoryLabel.text = weapon + $"\nHộp cứu thương   {supplies.Medkits} / {supplies.MedkitCapacity}";
            if (sporeStatusLabel != null)
            {
                bool collected = mission?.SporeHunt?.HasSample == true || village?.HasSporeSample == true;
                sporeStatusLabel.gameObject.SetActive(mission?.SporeHunt != null || collected);
                sporeStatusLabel.text = collected ? "Mẫu bào tử · Đã thu" : "Mẫu bào tử · Chưa thu";
            }
            if (vitalsPanel == null) return;
            vitalsPanel.SetActive(showOnFoot);
            healthText.text = $"MÁU   {health.CurrentHealth:0} / {health.MaxHealth:0}";
            staminaText.text = $"THỂ LỰC   {stamina.Current:0}";
            healthBar.rectTransform.anchorMax = new Vector2(health.CurrentHealth / health.MaxHealth, 1);
            staminaBar.rectTransform.anchorMax = new Vector2(stamina.Current / stamina.Maximum, 1);
            reticle.gameObject.SetActive(showOnFoot && input.CanControl && rifle.IsEquipped && !health.IsDead);
            reticle.color = Time.time - rifle.LastDamageHitTime < .15f ? new Color(1, .43f, .35f) : Color.white;
        }
    }
}
