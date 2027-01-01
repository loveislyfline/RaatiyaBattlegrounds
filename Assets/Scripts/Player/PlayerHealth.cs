using System;
using UnityEngine;
using Raatiya.Horror;

namespace Raatiya.Player
{
    /// <summary>
    /// Tracks player health, damage invulnerability cooldown, slow health regeneration
    /// near lit diyas, death state, and safe respawn for continuous testing.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health Settings")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float regenPerSecondNearDiya = 7f;
        [SerializeField] private float damageCooldown = 0.6f;

        private float _currentHealth;
        private float _lastDamageTime = -99f;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private PlayerMovement _movement;
        private MobileInput _mobileInput;
        private TorchController _torch;

        public float CurrentHealth => _currentHealth;
        public float MaxHealth => maxHealth;
        public float HealthNormalized => maxHealth > 0f ? Mathf.Clamp01(_currentHealth / maxHealth) : 0f;
        public bool IsDead { get; private set; }
        public bool IsNearDiya { get; private set; }

        public event Action<float, float> OnHealthChanged;
        public event Action<float> OnDamaged;
        public event Action OnDied;
        public event Action OnRespawned;

        private void Awake()
        {
            _currentHealth = maxHealth;
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;
            _movement = GetComponent<PlayerMovement>();
            _mobileInput = GetComponent<MobileInput>();
            _torch = GetComponent<TorchController>();
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }

        private void Update()
        {
            // Check safe diya proximity for healing & HUD status
            IsNearDiya = DiyaSafePoint.IsPositionNearLitDiya(transform.position);

            if (IsDead)
            {
                if (_mobileInput != null && _mobileInput.ConsumeRespawn())
                {
                    Respawn();
                }
                return;
            }

            // Regenerate health slowly while standing close to a lit diya
            if (IsNearDiya && _currentHealth < maxHealth)
            {
                _currentHealth = Mathf.Min(maxHealth, _currentHealth + regenPerSecondNearDiya * Time.deltaTime);
                OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            }
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;
            if (Time.time - _lastDamageTime < damageCooldown) return;

            _lastDamageTime = Time.time;
            _currentHealth = Mathf.Max(0f, _currentHealth - amount);

            OnDamaged?.Invoke(amount);
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);

            if (_currentHealth <= 0f)
            {
                IsDead = true;
                OnDied?.Invoke();
            }
        }

        public void Respawn()
        {
            IsDead = false;
            _currentHealth = maxHealth;
            _lastDamageTime = -99f;

            if (_movement != null)
            {
                _movement.TeleportTo(_spawnPosition, _spawnRotation);
            }
            if (_mobileInput != null)
            {
                _mobileInput.ResetStates();
            }
            if (_torch != null)
            {
                _torch.ResetTorch();
            }

            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            OnRespawned?.Invoke();
        }

        public void SetSpawnPoint(Vector3 position, Quaternion rotation)
        {
            _spawnPosition = position;
            _spawnRotation = rotation;
        }
    }
}
