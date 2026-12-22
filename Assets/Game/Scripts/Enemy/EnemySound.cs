using EchoesOfTheFog.Core;
using UnityEngine;

namespace EchoesOfTheFog.Enemy
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RunnerBrain), typeof(Health), typeof(AudioSource))]
    public sealed class EnemySound : MonoBehaviour
    {
        [SerializeField] private AudioClip vocal, hurt, death;
        private AudioSource source;
        private RunnerBrain brain;
        private Health health;
        private float previousHealth, nextHurt, nextVocal;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            brain = GetComponent<RunnerBrain>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            previousHealth = health.CurrentHealth;
            brain.AttackStarted += OnAttack;
            health.HealthChanged += OnHealth;
            health.Died += OnDeath;
        }

        private void OnDisable()
        {
            brain.AttackStarted -= OnAttack;
            health.HealthChanged -= OnHealth;
            health.Died -= OnDeath;
            source.Stop();
        }

        private void OnAttack(int index)
        {
            if (Time.time < nextVocal) return;
            nextVocal = Time.time + vocal.length;
            source.PlayOneShot(vocal, .58f);
        }

        private void OnHealth(float current, float maximum)
        {
            if (current < previousHealth && current > 0 && Time.time >= nextHurt)
            {
                nextHurt = Time.time + .55f;
                source.PlayOneShot(hurt, .38f);
            }
            previousHealth = current;
        }

        private void OnDeath()
        {
            source.Stop();
            source.PlayOneShot(death, .56f);
        }
    }
}
