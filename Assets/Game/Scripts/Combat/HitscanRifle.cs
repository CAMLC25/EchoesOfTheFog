using System;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Player;
using UnityEngine;

namespace EchoesOfTheFog.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader), typeof(Health))]
    public sealed class HitscanRifle : MonoBehaviour
    {
        [SerializeField] private RifleConfig config;
        [SerializeField] private Transform muzzle;
        [SerializeField] private LayerMask hitMask = ~0;
        [SerializeField] private LineRenderer tracer;
        [SerializeField] private Light muzzleLight;
        private PlayerInputReader input;
        private Health health;
        private PlayerEquipment equipment;
        private PlayerSupplies supplies;
        private PlayerSound sound;
        private Camera aimCamera;
        private WeaponAmmo ammo;
        private RifleShotEffects shotEffects;
        private float nextShotTime, reloadFinishTime;
        private float firePoseEndTime;

        public bool OwnsWeapon => equipment == null || equipment.HasWeapon;
        public bool IsEquipped => (equipment == null || equipment.WeaponDrawn) && (input == null || (!input.IsRepairing && !input.IsBandaging && !input.IsDriving));
        public int Loaded => OwnsWeapon ? ammo?.Loaded ?? 0 : 0;
        public int Reserve => OwnsWeapon ? ammo?.Reserve ?? 0 : 0;
        public int ReserveCapacity => ammo?.ReserveCapacity ?? 0;
        public bool CanReceiveAmmo => isActiveAndEnabled && OwnsWeapon && health != null && !health.IsDead && ammo != null && ammo.Reserve < ammo.ReserveCapacity;
        public int AddReserveAmmo(int amount) => CanReceiveAmmo ? ammo.AddReserve(amount) : 0;
        internal void RestoreCheckpointAmmo(int loaded, int reserve) => ammo.Restore(loaded, reserve);
        public bool IsReloading { get; private set; }
        internal float ReloadDuration => config.reloadDuration;
        public bool IsInFirePose => IsEquipped && isActiveAndEnabled && input != null && input.CanControl && health != null && !health.IsDead && !IsReloading
            && ((input.FireHeld && Loaded > 0) || Time.time < firePoseEndTime);
        public float LastDamageHitTime { get; private set; } = -100;
        public event Action ShotFired;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>(); health = GetComponent<Health>();
            equipment = GetComponent<PlayerEquipment>();
            supplies = GetComponent<PlayerSupplies>();
            sound = GetComponent<PlayerSound>();
            if (config == null || muzzle == null)
            {
                Debug.LogError("HitscanRifle needs its RifleConfig and muzzle.", this); enabled = false; return;
            }
            ammo = new WeaponAmmo(config.magazineSize, config.startingReserve, Mathf.Max(config.maximumReserve, config.startingReserve));
            shotEffects = new RifleShotEffects(transform, tracer, muzzleLight);
        }

        private void OnEnable() { if (health != null) health.Died += StopReload; }
        private void OnDisable()
        {
            if (health != null) health.Died -= StopReload;
            StopReload();
            shotEffects?.Clear();
        }

        private void OnDestroy() => shotEffects?.Dispose();

        private void Update()
        {
            if (Time.timeScale <= 0) shotEffects?.Clear();
            else shotEffects?.Tick();
            if (Time.timeScale <= 0 || health.IsDead) return;
            if (IsEquipped && IsReloading && Time.time >= reloadFinishTime)
            {
                ammo.CompleteReload();
                IsReloading = false;
                supplies?.Notify("Đã nạp đạn.");
            }
            if (input.ReloadPressed) TryStartReload();
            if (input.FirePressed && IsEquipped && !IsReloading && Loaded == 0) sound?.DryFire();
            if (input.FireHeld) TryFire();
        }

        public bool TryStartReload()
        {
            if (!isActiveAndEnabled || ammo == null || health.IsDead || !input.CanControl ||
                input.IsDriving || input.IsRepairing || input.IsBandaging || Time.timeScale <= 0) return false;
            if (IsReloading) return false; // The inventory already shows the reload status.
            if (!OwnsWeapon) { supplies?.Notify("Bạn chưa có súng."); return false; }
            if (!IsEquipped) { supplies?.Notify("Rút súng trước khi nạp đạn."); return false; }
            if (ammo.Loaded == ammo.Capacity) { supplies?.Notify("Băng đạn đã đầy."); return false; }
            if (!ammo.CanReload) { supplies?.Notify("Bạn đã hết đạn dự trữ."); return false; }
            IsReloading = true; reloadFinishTime = Time.time + config.reloadDuration; return true;
        }

        public bool TryFire()
        {
            if (!IsEquipped || !isActiveAndEnabled || ammo == null || health.IsDead || !input.CanControl || IsReloading || Time.time < nextShotTime || Loaded == 0) return false;
            if (aimCamera == null) aimCamera = Camera.main;
            if (aimCamera == null) return false;
            ammo.TryConsume(); nextShotTime = Time.time + config.fireInterval;
            firePoseEndTime = Time.time + 0.45f;
            Ray cameraRay = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            Vector3 target = cameraRay.GetPoint(config.range);
            if (Physics.Raycast(cameraRay, out var cameraHit, config.range, hitMask, QueryTriggerInteraction.Ignore)) target = cameraHit.point;
            Vector3 origin = muzzle.position;
            Vector3 direction = target - origin;
            float distance = Mathf.Min(config.range, direction.magnitude + 0.02f);
            Vector3 end = origin + direction.normalized * distance;
            RaycastHit hit;
            Vector3 chest = transform.position + Vector3.up * 1.3f;
            Vector3 toMuzzle = origin - chest;
            // A barrel protruding through a wall must not bypass cover just because
            // the camera can see around it. Check both chest-to-muzzle and muzzle-to-target.
            bool muzzleObstructed = Physics.Raycast(chest, toMuzzle.normalized, out hit, toMuzzle.magnitude, hitMask, QueryTriggerInteraction.Ignore);
            bool didHit = muzzleObstructed || Physics.Raycast(origin, direction.normalized, out hit, distance, hitMask, QueryTriggerInteraction.Ignore);
            IDamageable damageable = null;
            if (didHit)
            {
                end = hit.point;
                damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null) { damageable.TakeDamage(config.damage); LastDamageHitTime = Time.time; }
            }
            bool metal = false;
            if (didHit && damageable == null)
            {
                var material = hit.collider.GetComponent<Renderer>()?.sharedMaterial;
                metal = material != null && material.HasProperty("_Metallic") && material.GetFloat("_Metallic") >= .5f;
            }
            shotEffects?.Play(origin, end, muzzleObstructed, didHit, hit.normal, damageable != null, metal);
            ShotFired?.Invoke();
            return true;
        }

        private void StopReload() => IsReloading = false;

        internal void CancelWeaponActions()
        {
            StopReload();
            firePoseEndTime = 0;
            shotEffects?.Clear();
        }
    }
}
