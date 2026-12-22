using EchoesOfTheFog.Combat;
using EchoesOfTheFog.Core;
using UnityEngine;

namespace EchoesOfTheFog.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerSound : MonoBehaviour
    {
        [SerializeField] private AudioSource effects, footsteps, action;
        [SerializeField] private AudioClip shot, dryFire, reload, walk, run, hurt, punchSwing, punchHit, medkit, repair;
        private HitscanRifle rifle;
        private PlayerMotor motor;
        private PlayerInputReader input;
        private Health health;
        private Rigidbody body;
        private AudioClip currentAction;
        private bool running, paused;
        private float previousHealth;

        private void Awake()
        {
            rifle = GetComponent<HitscanRifle>();
            motor = GetComponent<PlayerMotor>();
            input = GetComponent<PlayerInputReader>();
            health = GetComponent<Health>();
            body = GetComponent<Rigidbody>();
        }

        private void OnEnable()
        {
            previousHealth = health.CurrentHealth;
            rifle.ShotFired += OnShot;
            health.HealthChanged += OnHealthChanged;
        }

        private void OnDisable()
        {
            rifle.ShotFired -= OnShot;
            health.HealthChanged -= OnHealthChanged;
            effects.Stop();
            footsteps.Stop();
            action.Stop();
            currentAction = null;
            paused = false;
        }

        private void Update()
        {
            bool isPaused = Time.timeScale <= 0;
            if (paused != isPaused)
            {
                paused = isPaused;
                if (paused) { effects.Pause(); footsteps.Pause(); action.Pause(); }
                else { effects.UnPause(); footsteps.UnPause(); action.UnPause(); }
            }
            if (paused) return;
            float level = GameAudioLevels.Get(AudioChannel.Effects);
            footsteps.volume = (motor.IsSprinting ? .31f : .23f) * level;
            action.volume = (currentAction == repair ? .1f : 1f) * level;

            bool onFoot = input.CanControl && !health.IsDead && !input.IsDriving;
            bool moving = onFoot && !input.IsRepairing && motor.IsGrounded
                && Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).sqrMagnitude > .36f;
            if (!moving) footsteps.Stop();
            else if (!footsteps.isPlaying || running != motor.IsSprinting)
            {
                running = motor.IsSprinting;
                footsteps.clip = running ? run : walk;
                footsteps.Play();
            }

            AudioClip nextAction = onFoot && input.IsRepairing ? repair : onFoot && rifle.IsReloading ? reload : null;
            if (nextAction == currentAction) return;
            currentAction = nextAction;
            action.Stop();
            if (nextAction == null) return;
            action.clip = nextAction;
            action.loop = nextAction == repair;
            action.volume = (nextAction == repair ? .1f : 1f) * level;
            action.pitch = nextAction == reload ? reload.length / rifle.ReloadDuration : 1f;
            action.Play();
        }

        private void OnShot() => Play(shot, .64f);
        internal void DryFire() => Play(dryFire, .33f);
        internal void PunchSwing() => Play(punchSwing, .56f);
        internal void PunchHit() => Play(punchHit, .42f);
        internal void Medkit() => Play(medkit, .54f);

        private void OnHealthChanged(float current, float maximum)
        {
            if (current < previousHealth && current > 0 && input.CanControl) Play(hurt, .64f);
            previousHealth = current;
        }

        private void Play(AudioClip clip, float volume)
        {
            if (isActiveAndEnabled && clip != null && Time.timeScale > 0) effects.PlayOneShot(clip, volume);
        }
    }
}
