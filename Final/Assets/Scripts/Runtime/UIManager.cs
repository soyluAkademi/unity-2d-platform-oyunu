using DG.Tweening;
using PayeGames.Platformer.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PayeGames.Platformer.UI
{
    // Ekrandaki HUD elemanlarını yönetir. Oyun mantığına müdahale etmez;
    // sadece event dinleyip görseli günceller.
    public class UIManager : MonoBehaviour
    {
        [Header("Health")]
        [Tooltip("Canı yayınlayan oyuncu. Inspector'dan bağlanır.")]
        [SerializeField] private PlayerHealth playerHealth;

        [Tooltip("Image Type = Filled olmalı")]
        [SerializeField] private Image healthFillImage;

        [Tooltip("Fill değişiminin kaç saniyede tamamlanacağı")]
        [SerializeField, Range(0.05f, 2f)] private float healthFillDuration = 0.35f;

        [Tooltip("Fill animasyonunun yumuşama eğrisi")]
        [SerializeField] private Ease healthFillEase = Ease.OutQuad;

        [Header("Collectables")]
        [Tooltip("Toplanan civata sayısını gösteren metin")]
        [SerializeField] private TMP_Text boltText;

        [Tooltip("Sayı arttığında metnin ne kadar büyüyeceği (1 = animasyon yok)")]
        [SerializeField, Range(1f, 2f)] private float boltPunchScale = 1.3f;

        [Tooltip("Büyü-küçül animasyonunun süresi")]
        [SerializeField, Range(0.05f, 1f)] private float boltPunchDuration = 0.25f;

        private Tween healthTween;
        private Tween boltTween;

        // Sahne kapanırken Instance getter'ı yeni bir GameManager doğurmasın diye
        // abone olunan örnek saklanır
        private GameManager gameManager;
        private Vector3 boltTextBaseScale = Vector3.one;

        private void Awake()
        {
            if (boltText != null)
            {
                boltTextBaseScale = boltText.rectTransform.localScale;
            }
        }

        private void OnEnable()
        {
            SubscribeHealth();
            SubscribeCollectables();
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= HandleHealthChanged;
            }

            if (gameManager != null)
            {
                gameManager.OnCollectableChanged -= HandleCollectableChanged;
                gameManager = null;
            }

            KillHealthTween();
            KillBoltTween();
        }

        private void SubscribeHealth()
        {
            if (playerHealth == null) return;

            playerHealth.OnHealthChanged += HandleHealthChanged;

            // Start'taki ilk yayını kaçırdıysak (UI sonradan açıldıysa) anlık değeri al
            SetHealthFill(GetRatio(playerHealth.CurrentHealth, playerHealth.MaxHealth), animate: false);
        }

        private void SubscribeCollectables()
        {
            if (boltText == null) return;

            gameManager = GameManager.Instance;
            gameManager.OnCollectableChanged += HandleCollectableChanged;

            SetBoltText(gameManager.GetCount(CollectableType.Bolt), animate: false);
        }

        private void HandleCollectableChanged(CollectableType type, int total)
        {
            if (type != CollectableType.Bolt) return;

            SetBoltText(total, animate: true);
        }

        private void SetBoltText(int total, bool animate)
        {
            if (boltText == null) return;

            boltText.SetText("{0}", total); // string allocation yapmadan yazar

            if (!animate) return;

            KillBoltTween();

            boltTween = boltText.rectTransform
                .DOScale(boltTextBaseScale * boltPunchScale, boltPunchDuration * 0.5f)
                .SetLoops(2, LoopType.Yoyo)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);
        }

        private void KillBoltTween()
        {
            if (boltTween == null) return;

            boltTween.Kill();
            boltTween = null;

            // Yarıda kalan tween büyümüş ölçeği bırakmasın
            if (boltText != null)
            {
                boltText.rectTransform.localScale = boltTextBaseScale;
            }
        }

        private void HandleHealthChanged(int currentHealth, int maxHealth)
        {
            SetHealthFill(GetRatio(currentHealth, maxHealth), animate: true);
        }

        private void SetHealthFill(float targetRatio, bool animate)
        {
            if (healthFillImage == null) return;

            KillHealthTween();

            if (!animate)
            {
                healthFillImage.fillAmount = targetRatio;
                return;
            }

            healthTween = healthFillImage
                .DOFillAmount(targetRatio, healthFillDuration)
                .SetEase(healthFillEase)
                .SetLink(gameObject); // obje yok olursa tween de ölsün
        }

        private void KillHealthTween()
        {
            if (healthTween == null) return;

            healthTween.Kill();
            healthTween = null;
        }

        private static float GetRatio(int current, int max) =>
            max <= 0 ? 0f : Mathf.Clamp01((float)current / max);
    }
}
