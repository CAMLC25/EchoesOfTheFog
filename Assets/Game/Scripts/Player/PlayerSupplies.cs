using System;
using EchoesOfTheFog.Combat;
using EchoesOfTheFog.Core;
using UnityEngine;

namespace EchoesOfTheFog.Player
{
    [DisallowMultipleComponent, RequireComponent(typeof(Health), typeof(PlayerInputReader))]
    public sealed class PlayerSupplies : MonoBehaviour
    {
        [SerializeField, Min(1)] private int medkitCapacity = 3;
        [SerializeField, Min(1)] private float healing = 40;
        private Health health;
        private PlayerInputReader input;
        private PlayerSound sound;
        public int Medkits { get; private set; }
        public int MedkitCapacity => medkitCapacity;
        internal const float HealDuration = 3f;
        public float HealingRemaining { get; private set; }
        public bool CanReceiveMedkit => isActiveAndEnabled && health != null && !health.IsDead && Medkits < medkitCapacity;
        public event Action<string> Feedback;
        private void Awake() { health = GetComponent<Health>(); input = GetComponent<PlayerInputReader>(); sound = GetComponent<PlayerSound>(); }
        private void Update()
        {
            if (health.IsDead) { HealingRemaining = 0; return; }
            if (HealingRemaining > 0)
            {
                HealingRemaining = Mathf.Max(0, HealingRemaining - Time.deltaTime);
                if (HealingRemaining == 0)
                {
                    float before = health.CurrentHealth;
                    health.Heal(healing);
                    Notify($"Đã hồi {health.CurrentHealth - before:0} máu");
                }
            }
            if (input.UseMedkitPressed) TryUseMedkit();
        }
        public int AddMedkits(int count)
        {
            if (count <= 0 || !CanReceiveMedkit) return 0;
            int accepted = Math.Min(count, medkitCapacity - Medkits);
            Medkits += accepted; Notify($"+{accepted} hộp cứu thương"); return accepted;
        }
        public void Notify(string message) => Feedback?.Invoke(message);
        internal void RestoreCheckpoint(int medkits, float healingRemaining)
        {
            Medkits = Mathf.Clamp(medkits, 0, medkitCapacity);
            HealingRemaining = Mathf.Clamp(healingRemaining, 0, HealDuration);
        }
        public bool TryUseMedkit()
        {
            if (!isActiveAndEnabled || health.IsDead || !input.CanControl || input.IsDriving || input.IsRepairing || Time.timeScale <= 0) return false;
            if (HealingRemaining > 0) return false; // The HUD is already showing the countdown.
            if (health.CurrentHealth >= health.MaxHealth) { Notify("Máu của bạn đã đầy."); return false; }
            if (Medkits == 0) { Notify("Bạn không còn hộp cứu thương."); return false; }
            Medkits--;
            HealingRemaining = HealDuration;
            input.SuppressFireUntilRelease();
            GetComponent<HitscanRifle>()?.CancelWeaponActions();
            sound?.Medkit();
            return true;
        }
    }
}
