using System;
using EchoesOfTheFog.Core;
using UnityEngine;

namespace EchoesOfTheFog.Player
{
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Health))]
    public sealed class PlayerEquipment : MonoBehaviour
    {
        [SerializeField] private bool startEquipped = true;
        [SerializeField] private GameObject weaponVisual;
        private Health health;
        private PlayerInputReader input;
        public bool HasWeapon { get; private set; }
        public bool WeaponDrawn { get; private set; }
        internal void UpdateWeaponVisibility()
        {
            bool visible = WeaponDrawn && (input == null || (!input.IsRepairing && !input.IsBandaging));
            if (weaponVisual != null && weaponVisual.activeSelf != visible) weaponVisual.SetActive(visible);
        }
        public GameObject WeaponVisual => weaponVisual;
        public event Action WeaponEquipped;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            health = GetComponent<Health>(); HasWeapon = WeaponDrawn = startEquipped;
            if (weaponVisual == null) { Debug.LogError("PlayerEquipment needs its weapon visual.", this); enabled = false; return; }
            weaponVisual.SetActive(HasWeapon);
        }

        private void LateUpdate()
        {
            if (!health.IsDead) UpdateWeaponVisibility();
        }
        public bool TryEquipWeapon()
        {
            if (!isActiveAndEnabled || HasWeapon || health.IsDead || weaponVisual == null) return false;
            HasWeapon = WeaponDrawn = true; weaponVisual.SetActive(true);
            GetComponent<PlayerInputReader>()?.SuppressFireUntilRelease();
            WeaponEquipped?.Invoke(); return true;
        }

        public void ToggleWeapon()
        {
            if (!isActiveAndEnabled || !HasWeapon || health.IsDead || weaponVisual == null) return;
            WeaponDrawn = !WeaponDrawn;
            weaponVisual.SetActive(WeaponDrawn);
            GetComponent<PlayerInputReader>()?.SuppressFireUntilRelease();
            GetComponent<Combat.HitscanRifle>()?.CancelWeaponActions();
        }

        internal void RestoreCheckpoint(bool hasWeapon, bool weaponDrawn)
        {
            HasWeapon = hasWeapon;
            WeaponDrawn = hasWeapon && weaponDrawn;
            weaponVisual.SetActive(WeaponDrawn);
        }
    }
}
