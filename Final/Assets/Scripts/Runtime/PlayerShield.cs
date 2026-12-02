using System;
using UnityEngine;

namespace PayeGames.Platformer.Player
{
    // Oyuncunun koruyucu kalkanı. Player'ın kök objesine eklenir, görsel olarak
    // child'daki kalkan objesini (shieldVisual) açıp kapatır.
    // Kalkan aktifken PlayerHealth hasarı tamamen yok sayar; bu yüzden kalkanın
    // kendi Collider2D'sine ihtiyacı yoktur.
    public class PlayerShield : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Player altındaki kalkan görseli (PlayerShield objesi)")]
        [SerializeField] private GameObject shieldVisual;

        [Header("Behaviour")]
        [Tooltip("Varsayılan koruma süresi (saniye). 0 ise süresizdir, sadece hasarla kırılır.")]
        [SerializeField, Min(0f)] private float defaultDuration = 8f;

        [Tooltip("Açıkken engellenen ilk hasarda kalkan kırılır; kapalıyken süre dolana kadar korur.")]
        [SerializeField] private bool breakOnHit;

        [Tooltip("Kalkan aktifken tekrar toplanırsa süre sıfırdan başlar; kapalıyken kalan süreye eklenir.")]
        [SerializeField] private bool restartTimerOnPickup = true;

        [Header("Debug")]
        [Tooltip("Kalkan durum değişikliklerini Console'a yazar")]
        [SerializeField] private bool logDebugInfo;

        /// <summary>Kalkan açılıp kapandığında tetiklenir (true = aktif).</summary>
        public event Action<bool> OnShieldChanged;

        /// <summary>Kalkan bir hasarı engellediğinde tetiklenir (ses/efekt için).</summary>
        public event Action OnDamageBlocked;

        public bool IsActive { get; private set; }

        /// <summary>Kalan koruma süresi. Süresiz kalkanda <see cref="Mathf.Infinity"/>.</summary>
        public float RemainingTime { get; private set; }

        private bool IsTimed => !float.IsInfinity(RemainingTime);

        private string DurationText => IsTimed ? $"{RemainingTime:0.0}s" : "süresiz";

        private void Awake()
        {
            SetVisualActive(false);
        }

        private void Update()
        {
            if (!IsActive) return;
            if (!IsTimed) return;

            RemainingTime -= Time.deltaTime;
            if (RemainingTime > 0f) return;

            Deactivate();
            Log("Süre doldu, kalkan kapandı.");
        }

        /// <summary>Kalkanı varsayılan süreyle açar. Collectable bunu çağırır.</summary>
        public void Activate() => Activate(defaultDuration);

        /// <summary>Kalkanı verilen süreyle açar. duration 0 ise süresizdir.</summary>
        public void Activate(float duration)
        {
            RemainingTime = CalculateRemainingTime(duration);

            if (IsActive)
            {
                Log($"Süre yenilendi: {DurationText}");
                return;
            }

            IsActive = true;
            SetVisualActive(true);
            OnShieldChanged?.Invoke(true);
            Log($"Kalkan açıldı ({DurationText}).");
        }

        private float CalculateRemainingTime(float duration)
        {
            if (duration <= 0f) return Mathf.Infinity;

            // Süresiz kalkan, süreli bir toplama ile kısaltılmaz
            if (IsActive && !IsTimed) return Mathf.Infinity;
            if (IsActive && !restartTimerOnPickup) return RemainingTime + duration;

            return duration;
        }

        public void Deactivate()
        {
            if (!IsActive) return;

            IsActive = false;
            RemainingTime = 0f;
            SetVisualActive(false);
            OnShieldChanged?.Invoke(false);
        }

        /// <summary>
        /// PlayerHealth hasar almadan önce çağırır. Hasar engellendiyse true döner.
        /// </summary>
        public bool TryBlockDamage()
        {
            if (!IsActive) return false;

            OnDamageBlocked?.Invoke();

            if (breakOnHit)
            {
                Deactivate();
                Log("Hasar engellendi, kalkan kırıldı.");
                return true;
            }

            Log("Hasar engellendi.");
            return true;
        }

        private void SetVisualActive(bool isVisible)
        {
            if (shieldVisual == null) return;

            shieldVisual.SetActive(isVisible);
        }

        private void Log(string message)
        {
            if (!logDebugInfo) return;

            Debug.Log($"{nameof(PlayerShield)}: {message}", this);
        }
    }
}
