using System;
using UnityEngine;

namespace PayeGames.Platformer.Player
{
    // Oyuncunun canını tutar. Hasar/ölüm mantığı burada; UI ve diğer sistemler
    // event'leri dinler, bu sınıfa geri referans vermez.
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health")]
        [Tooltip("Başlangıç ve üst sınır can değeri")]
        [SerializeField, Range(1, 100)] private int maxHealth = 5;

        [Tooltip("Sadece izleme amaclidir; oyun basinda maxHealth ile ezilir")]
        [SerializeField] private int currentHealth;

        /// <summary>Can değiştiğinde tetiklenir: (currentHealth, maxHealth).</summary>
        public event Action<int, int> OnHealthChanged;

        /// <summary>Ölümcül olmayan hasar alındığında tetiklenir (hit animasyonu, ses vb.).</summary>
        public event Action OnDamaged;

        /// <summary>Can sıfıra düştüğünde bir kez tetiklenir.</summary>
        public event Action OnDied;

        public int MaxHealth => maxHealth;
        public int CurrentHealth => currentHealth;
        public bool IsAlive => currentHealth > 0;

        private PlayerController playerController;
        private PlayerShield shield;

        private void Awake()
        {
            currentHealth = maxHealth;
            playerController = GetComponent<PlayerController>();
            shield = GetComponent<PlayerShield>();
        }

        private void Start()
        {
            // UI'ın başlangıç değerini yakalaması için Start'ta yayınlanır
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0) return;
            if (!IsAlive) return;

            // Kalkan aktifken hasar tamamen yok sayılır (knockback de uygulanmaz)
            if (shield != null && shield.TryBlockDamage()) return;

            currentHealth = Mathf.Max(currentHealth - amount, 0);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth == 0)
            {
                Die();
                return;
            }

            // Ölmediyse geri savrulur; ölümde obje kapandığı için knockback anlamsız
            if (playerController != null)
            {
                playerController.ApplyKnockback();
            }

            OnDamaged?.Invoke();
        }

        public void Heal(int amount)
        {
            if (amount <= 0) return;
            if (!IsAlive) return;

            currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        private void Die()
        {
            // Ölünce input kesilir, aksi hâlde obje kapanana kadar son input'la hareket eder
            if (playerController != null)
            {
                playerController.enabled = false;
            }

            // Kalan hız sıfırlanmazsa karakter kapanmadan önce kaydığı yöne savrulur
            if (TryGetComponent(out Rigidbody2D body))
            {
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }

            // Obje kapanmadan önce haber verilir; respawn/UI dinleyicileri
            // bu noktada hâlâ sahnedeki referanslara erişebilir.
            OnDied?.Invoke();

            gameObject.SetActive(false);
        }
    }
}
